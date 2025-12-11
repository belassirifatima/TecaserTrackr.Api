using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Interfaces;
using TecaserTrackr.Api.Models;
using TecaserTrackr.Api.Models.Auth;
using TecaserTrackr.Api.Services;
using TecaserTrackr.Api.Services.Exceptions;

namespace TecaserTrackr.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly UserManager<Personne> _userManager;
    private readonly SignInManager<Personne> _signInManager;
    private readonly IConfiguration _config;
    private readonly EmailService _emailService;
    private readonly ILogger<AuthController> _logger;
    private readonly IUnitOfWork _unitOfWork;

    public AuthController(
        UserManager<Personne> userManager,
        SignInManager<Personne> signInManager,
        IConfiguration config,
        EmailService emailService,
        ILogger<AuthController> logger,
        IUnitOfWork unitOfWork)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _config = config;
        _emailService = emailService;
        _logger = logger;
        _unitOfWork = unitOfWork;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginModel model)
    {
        if (!ModelState.IsValid)
        {
            _logger.LogWarning("Tentative de login avec des données invalides : {Errors}", string.Join(", ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            return BadRequest(ModelState.Values.SelectMany(v => v.Errors).Select(e => new ErrorResponse { Code = "INVALID_MODEL", Message = e.ErrorMessage }));
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null)
        {
            _logger.LogWarning("Tentative de login avec email inconnu : {Email}", model.Email);
            return Unauthorized(new[] { new ErrorResponse { Code = "INVALID_CREDENTIALS", Message = "Identifiants incorrects." } });
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            if (result.IsLockedOut)
            {
                _logger.LogWarning("Compte verrouillé pour l'utilisateur {Email}.", model.Email);
                return StatusCode(429, new[] { new ErrorResponse { Code = "ACCOUNT_LOCKED", Message = "Compte verrouillé. Veuillez réessayer plus tard." } });
            }
            _logger.LogWarning("Échec de connexion pour l'utilisateur {Email}.", model.Email);
            return Unauthorized(new[] { new ErrorResponse { Code = "INVALID_CREDENTIALS", Message = "Identifiants incorrects." } });
        }

        var (accessToken, refreshToken) = await GenerateTokens(user);
        _logger.LogInformation("Connexion réussie pour l'utilisateur {Email}.", model.Email);

        return Ok(new
        {
            AccessToken = accessToken.Token,
            AccessTokenExpires = accessToken.Expires,
            RefreshToken = refreshToken.Token,
            RefreshTokenExpires = refreshToken.ExpiresAt,
            MustChangePassword = user.MustChangePassword
        });
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenModel model)
    {
        if (!ModelState.IsValid)
        {
            _logger.LogWarning("Tentative de rafraîchissement de token avec des données invalides.");
            return BadRequest(ModelState.Values.SelectMany(v => v.Errors).Select(e => new ErrorResponse { Code = "INVALID_MODEL", Message = e.ErrorMessage }));
        }

        var refreshToken = await _unitOfWork.GetDbContext().RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(rt => rt.Token == model.RefreshToken && !rt.IsRevoked);

        if (refreshToken == null || refreshToken.ExpiresAt < DateTime.UtcNow)
        {
            _logger.LogWarning("Tentative de rafraîchissement avec un token invalide ou expiré.");
            return Unauthorized(new[] { new ErrorResponse { Code = "INVALID_REFRESH_TOKEN", Message = "Token de rafraîchissement invalide ou expiré." } });
        }

        var user = await _userManager.FindByIdAsync(refreshToken.UserId.ToString());
        if (user == null)
        {
            _logger.LogWarning("Utilisateur non trouvé pour le token de rafraîchissement.");
            return Unauthorized(new[] { new ErrorResponse { Code = "USER_NOT_FOUND", Message = "Utilisateur non trouvé." } });
        }

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            refreshToken.IsRevoked = true;
            _unitOfWork.GetDbContext().RefreshTokens.Update(refreshToken);

            var (accessToken, newRefreshToken) = await GenerateTokens(user);
            _unitOfWork.GetDbContext().RefreshTokens.Add(newRefreshToken);

            await _unitOfWork.CommitTransactionAsync();
            _logger.LogInformation("Token rafraîchi avec succès pour l'utilisateur {Email}.", user.Email);

            return Ok(new
            {
                AccessToken = accessToken.Token,
                AccessTokenExpires = accessToken.Expires,
                RefreshToken = newRefreshToken.Token,
                RefreshTokenExpires = newRefreshToken.ExpiresAt,
                MustChangePassword = user.MustChangePassword
            });
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Erreur lors du rafraîchissement du token pour l'utilisateur {Email}.", user.Email);
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors du rafraîchissement du token." } });
        }
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
    {
        if (!ModelState.IsValid)
        {
            _logger.LogWarning("Tentative de changement de mot de passe avec des données invalides : {Errors}", string.Join(", ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            return BadRequest(ModelState.Values.SelectMany(v => v.Errors).Select(e => new ErrorResponse { Code = "INVALID_MODEL", Message = e.ErrorMessage }));
        }

        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            _logger.LogWarning("Utilisateur non trouvé pour changement de mot de passe : {UserId}", userId);
            return NotFound(new[] { new ErrorResponse { Code = "USER_NOT_FOUND", Message = "Utilisateur non trouvé." } });
        }

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var result = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                _logger.LogWarning("Échec du changement de mot de passe pour l'utilisateur {UserId}: {Errors}", userId, string.Join(", ", result.Errors.Select(e => e.Description)));
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(result.Errors.Select(e => new ErrorResponse { Code = e.Code, Message = e.Description }));
            }

            user.MustChangePassword = false;
            await _userManager.UpdateAsync(user);

            _unitOfWork.GetDbContext().AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Action = "ChangePassword",
                Timestamp = DateTime.UtcNow,
                Details = $"Mot de passe changé pour l'utilisateur {user.Email}"
            });

            await _unitOfWork.CommitTransactionAsync();
            _logger.LogInformation("Mot de passe changé avec succès pour l'utilisateur {UserId}.", userId);
            return Ok("Mot de passe changé avec succès.");
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Erreur lors du changement de mot de passe pour l'utilisateur {UserId}.", userId);
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors du changement de mot de passe." } });
        }
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordModel model)
    {
        if (!ModelState.IsValid)
        {
            _logger.LogWarning("Tentative de demande de réinitialisation avec email invalide : {Email}", model.Email);
            return BadRequest(ModelState.Values.SelectMany(v => v.Errors).Select(e => new ErrorResponse { Code = "INVALID_MODEL", Message = e.ErrorMessage }));
        }

        var frontendBaseUrl = _config["Frontend:BaseUrl"];
        if (string.IsNullOrWhiteSpace(frontendBaseUrl))
        {
            _logger.LogError("Frontend:BaseUrl non configuré dans appsettings.json.");
            return StatusCode(500, new[] { new ErrorResponse { Code = "CONFIG_ERROR", Message = "Configuration serveur incorrecte." } });
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null)
        {
            _logger.LogInformation("Demande de réinitialisation pour email inconnu : {Email}", model.Email);
            return Ok("Si un compte existe avec cet email, un lien a été envoyé.");
        }

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var lastRequest = user.LastPasswordResetRequest;
            if (lastRequest != null && (DateTime.UtcNow - lastRequest.Value).TotalMinutes < 5)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(new[] { new ErrorResponse { Code = "TOO_MANY_REQUESTS", Message = "Veuillez attendre 5 minutes avant de redemander un lien de réinitialisation." } });
            }

            user.LastPasswordResetRequest = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var resetLink = $"{frontendBaseUrl}/reset-password?email={Uri.EscapeDataString(model.Email)}&token={Uri.EscapeDataString(token)}";

            await _emailService.SendPasswordResetEmail(user.Email, $"{user.Prenom} {user.Nom}", resetLink);

            _unitOfWork.GetDbContext().AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Action = "ForgotPassword",
                Timestamp = DateTime.UtcNow,
                Details = $"Demande de réinitialisation de mot de passe pour {user.Email}"
            });

            await _unitOfWork.CommitTransactionAsync();
            _logger.LogInformation("Lien de réinitialisation envoyé à l'utilisateur {Email}.", model.Email);
            return Ok("Si un compte existe avec cet email, un lien a été envoyé.");
        }
        catch (EmailSendException ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Erreur lors de l'envoi de l'email de réinitialisation pour {Email}.", model.Email);
            return StatusCode(500, new[] { new ErrorResponse { Code = "EMAIL_SEND_FAILED", Message = "Une erreur est survenue. Veuillez réessayer plus tard." } });
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Erreur lors de la demande de réinitialisation pour {Email}.", model.Email);
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Une erreur est survenue. Veuillez réessayer plus tard." } });
        }
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordModel model)
    {
        if (!ModelState.IsValid)
        {
            _logger.LogWarning("Tentative de réinitialisation de mot de passe avec données invalides : {Email}", model.Email);
            return BadRequest(ModelState.Values.SelectMany(v => v.Errors).Select(e => new ErrorResponse { Code = "INVALID_MODEL", Message = e.ErrorMessage }));
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null)
        {
            _logger.LogWarning("Tentative de réinitialisation pour email inconnu : {Email}", model.Email);
            return Ok("Si un compte existe avec cet email, un lien a été envoyé.");
        }

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var result = await _userManager.ResetPasswordAsync(user, model.Token, model.NewPassword);
            if (!result.Succeeded)
            {
                _logger.LogWarning("Échec de la réinitialisation du mot de passe pour {Email}: {Errors}", model.Email, string.Join(", ", result.Errors.Select(e => e.Description)));
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(result.Errors.Select(e => new ErrorResponse { Code = e.Code, Message = e.Description }));
            }

            user.MustChangePassword = false;
            await _userManager.UpdateAsync(user);

            _unitOfWork.GetDbContext().AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Action = "ResetPassword",
                Timestamp = DateTime.UtcNow,
                Details = $"Mot de passe réinitialisé pour l'utilisateur {user.Email}"
            });

            await _unitOfWork.CommitTransactionAsync();
            _logger.LogInformation("Mot de passe réinitialisé avec succès pour l'utilisateur {Email}.", model.Email);
            return Ok("Mot de passe réinitialisé avec succès.");
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Erreur lors de la réinitialisation du mot de passe pour {Email}.", model.Email);
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors de la réinitialisation du mot de passe." } });
        }
    }

        private async Task<(JwtToken AccessToken, RefreshToken RefreshToken)> GenerateTokens(Personne user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, (await _userManager.GetRolesAsync(user)).FirstOrDefault() ?? "")
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        if (!int.TryParse(_config["Jwt:AccessTokenExpireHours"], out var accessExpireHours))
        {
            _logger.LogWarning("Valeur Jwt:AccessTokenExpireHours invalide dans la configuration. Utilisation de la valeur par défaut (1 heure).");
            accessExpireHours = 1;
        }

        var accessExpires = DateTime.UtcNow.AddHours(accessExpireHours);
        var accessToken = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: accessExpires,
            signingCredentials: creds);

        if (!int.TryParse(_config["Jwt:RefreshTokenExpireDays"], out var refreshExpireDays))
        {
            _logger.LogWarning("Valeur Jwt:RefreshTokenExpireDays invalide dans la configuration. Utilisation de la valeur par défaut (7 jours).");
            refreshExpireDays = 7;
        }

        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Token = GenerateRefreshToken(),
            IssuedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(refreshExpireDays),
            IsRevoked = false
        };

        return (new JwtToken { Token = new JwtSecurityTokenHandler().WriteToken(accessToken), Expires = accessExpires }, refreshToken);
    }

    private string GenerateRefreshToken()
    {
        var bytes = new byte[64];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(bytes);
        }
        return Convert.ToBase64String(bytes);
    }
}

public class JwtToken
{
    public string Token { get; set; }
    public DateTime Expires { get; set; }
}

public class RefreshTokenModel
{
    [Required(ErrorMessage = "Le refresh token est requis.")]
    public string RefreshToken { get; set; }
}