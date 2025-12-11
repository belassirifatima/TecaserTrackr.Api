using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Interfaces;
using TecaserTrackr.Api.Models;
using TecaserTrackr.Api.Services;
using TecaserTrackr.Api.Services.Exceptions;

namespace TecaserTrackr.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
//[Authorize(Roles = "Admin")]
public class PersonnesController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<Personne> _userManager;
    private readonly EmailService _emailService;
    private readonly ILogger<PersonnesController> _logger;

    public PersonnesController(IUnitOfWork unitOfWork, UserManager<Personne> userManager, EmailService emailService, ILogger<PersonnesController> logger)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _emailService = emailService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? nom, [FromQuery] string? email, [FromQuery] int page = 1, [FromQuery] int size = 50)
    {
        var query = _unitOfWork.GetDbContext().Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(nom))
            query = query.Where(p => p.Nom.Contains(nom));
        if (!string.IsNullOrWhiteSpace(email))
            query = query.Where(p => p.Email.Contains(email));

        var total = await query.CountAsync();
        var personnes = await query.OrderBy(p => p.Nom)
            .Select(p => new PersonneDto
            {
                Id = p.Id,
                Nom = p.Nom,
                Prenom = p.Prenom,
                Email = p.Email,
                Fonction = p.Fonction,
                TauxHorairePersonne = p.TauxHorairePersonne
            })
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync();

        return Ok(new { Personnes = personnes, TotalCount = total, Page = page, Size = size });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var personne = await _unitOfWork.GetDbContext().Users.AsNoTracking()
            .Select(p => new PersonneDto
            {
                Id = p.Id,
                Nom = p.Nom,
                Prenom = p.Prenom,
                Email = p.Email,
                Fonction = p.Fonction,
                TauxHorairePersonne = p.TauxHorairePersonne
            })
            .FirstOrDefaultAsync(p => p.Id == id);

        if (personne == null)
            return NotFound(new[] { new ErrorResponse { Code = "PERSONNE_NOT_FOUND", Message = "Personne non trouvée." } });

        return Ok(personne);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePersonneDto dto)
    {
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var personne = new Personne
            {
                Id = Guid.NewGuid(),
                UserName = dto.Email,
                Email = dto.Email,
                Nom = dto.Nom,
                Prenom = dto.Prenom,
                Fonction = dto.Fonction,
                TauxHorairePersonne = dto.TauxHorairePersonne,
                MustChangePassword = true
            };

            var tempPassword = GenerateTempPassword();
            var result = await _userManager.CreateAsync(personne, tempPassword);
            if (!result.Succeeded)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(result.Errors.Select(e => new ErrorResponse { Code = e.Code, Message = e.Description }));
            }

            await _userManager.AddToRoleAsync(personne, dto.Role);

            try
            {
                await _emailService.SendWelcomeEmail(dto.Email, $"{dto.Prenom} {dto.Nom}", tempPassword);
            }
            catch (EmailSendException ex)
            {
                _logger.LogWarning(ex, "Échec de l'envoi de l'email d'invitation à {Email}.", dto.Email);
                await _unitOfWork.CommitTransactionAsync();
                return Ok(new { User = MapToDto(personne), Warning = "Échec de l'envoi de l'email d'invitation." });
            }

            await _unitOfWork.CommitTransactionAsync();
            return CreatedAtAction(nameof(GetById), new { id = personne.Id }, MapToDto(personne));
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync();
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors de la création de la personne." } });
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePersonneDto dto)
    {
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var personne = await _userManager.FindByIdAsync(id.ToString());
            if (personne == null)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return NotFound(new[] { new ErrorResponse { Code = "PERSONNE_NOT_FOUND", Message = "Personne non trouvée." } });
            }

            if (dto.Email != personne.Email && await _userManager.FindByEmailAsync(dto.Email) != null)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(new[] { new ErrorResponse { Code = "EMAIL_EXISTS", Message = "Nouvel email déjà utilisé." } });
            }

            personne.Nom = dto.Nom;
            personne.Prenom = dto.Prenom;
            personne.Fonction = dto.Fonction;
            personne.TauxHorairePersonne = dto.TauxHorairePersonne;
            personne.Email = dto.Email;
            personne.UserName = dto.Email;

            var result = await _userManager.UpdateAsync(personne);
            if (!result.Succeeded)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(result.Errors.Select(e => new ErrorResponse { Code = e.Code, Message = e.Description }));
            }

            if (!string.IsNullOrEmpty(dto.Role) && (dto.Role == "Admin" || dto.Role == "User"))
            {
                var currentRoles = await _userManager.GetRolesAsync(personne);
                if (dto.Role != currentRoles.FirstOrDefault())
                {
                    await _userManager.RemoveFromRolesAsync(personne, currentRoles);
                    await _userManager.AddToRoleAsync(personne, dto.Role);
                }
            }

            await _unitOfWork.CommitTransactionAsync();
            return Ok(MapToDto(personne));
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync();
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors de la mise à jour de la personne." } });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var personne = await _userManager.FindByIdAsync(id.ToString());
            if (personne == null)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return NotFound(new[] { new ErrorResponse { Code = "PERSONNE_NOT_FOUND", Message = "Personne non trouvée." } });
            }

            var hasPointages = await _unitOfWork.GetDbContext().Pointages.AnyAsync(p => p.PersonneId == id);
            var hasAffectations = await _unitOfWork.GetDbContext().Affectations.AnyAsync(a => a.PersonneId == id);
            if (hasPointages || hasAffectations)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(new[] { new ErrorResponse { Code = "PERSONNE_HAS_DEPENDENCIES", Message = "Impossible de supprimer une personne avec des pointages ou affectations associés." } });
            }

            var result = await _userManager.DeleteAsync(personne);
            if (!result.Succeeded)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(result.Errors.Select(e => new ErrorResponse { Code = e.Code, Message = e.Description }));
            }

            await _unitOfWork.CommitTransactionAsync();
            return NoContent();
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync();
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors de la suppression de la personne." } });
        }
    }

    private PersonneDto MapToDto(Personne p) => new()
    {
        Id = p.Id,
        Nom = p.Nom,
        Prenom = p.Prenom,
        Email = p.Email,
        Fonction = p.Fonction,
        TauxHorairePersonne = p.TauxHorairePersonne
    };

    private string GenerateTempPassword()
    {
        const string upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        const string lower = "abcdefghijklmnopqrstuvwxyz";
        const string digits = "0123456789";
        const string special = "!@#$%^&*";
        const int length = 12;
        var allChars = upper + lower + digits + special;
        var bytes = new byte[length];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(bytes);
        }
        var password = new char[length];
        password[0] = upper[bytes[0] % upper.Length];
        password[1] = lower[bytes[1] % lower.Length];
        password[2] = digits[bytes[2] % digits.Length];
        password[3] = special[bytes[3] % special.Length];
        for (int i = 4; i < length; i++)
        {
            password[i] = allChars[bytes[i] % allChars.Length];
        }
        for (int i = length - 1; i > 0; i--)
        {
            int j = bytes[i] % (i + 1);
            (password[i], password[j]) = (password[j], password[i]);
        }
        return new string(password);
    }
}

public class PersonneDto
{
    public Guid Id { get; set; }
    public string Nom { get; set; }
    public string Prenom { get; set; }
    public string Email { get; set; }
    public string? Fonction { get; set; }
    public decimal TauxHorairePersonne { get; set; }
}

public class CreatePersonneDto
{
    public string Nom { get; set; }
    public string Prenom { get; set; }
    public string Email { get; set; }
    public string? Fonction { get; set; }
    public decimal TauxHorairePersonne { get; set; }
    public string Role { get; set; }
}

public class UpdatePersonneDto
{
    public string Nom { get; set; }
    public string Prenom { get; set; }
    public string Email { get; set; }
    public string? Fonction { get; set; }
    public decimal TauxHorairePersonne { get; set; }
    public string? Role { get; set; }
}