using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Interfaces;
using TecaserTrackr.Api.Models.Dto;
using TecaserTrackr.Api.Models;
using TecaserTrackr.Api.Services;

namespace TecaserTrackr.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
//[Authorize]
public class PointageController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly PointageService _pointageService;
    private readonly ILogger<PointageController> _logger;

    public PointageController(IUnitOfWork unitOfWork, PointageService pointageService, ILogger<PointageController> logger)
    {
        _unitOfWork = unitOfWork;
        _pointageService = pointageService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] Guid? projetId, [FromQuery] DateOnly? dateDebut, [FromQuery] DateOnly? dateFin, [FromQuery] int page = 1, [FromQuery] int size = 50)
    {
        if (page < 1 || size < 1)
        {
            _logger.LogWarning("Requête GetAll avec page ({Page}) ou size ({Size}) invalide.", page, size);
            return BadRequest("Page et size doivent être supérieurs à 0.");
        }

        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
        var isAdmin = User.IsInRole("Admin");

        var query = _unitOfWork.GetDbContext().Pointages.AsNoTracking().AsQueryable();
        if (!isAdmin)
            query = query.Where(p => p.PersonneId == userId);
        if (projetId.HasValue)
            query = query.Where(p => p.ProjetId == projetId.Value);
        if (dateDebut.HasValue)
            query = query.Where(p => p.Date >= dateDebut.Value);
        if (dateFin.HasValue)
            query = query.Where(p => p.Date <= dateFin.Value);

        var total = await query.CountAsync();
        var pointages = await query.OrderBy(p => p.Date).ThenBy(p => p.HeureDebut)
            .Skip((page - 1) * size).Take(size).ToListAsync();

        _logger.LogInformation("GetAll retourné {Count} pointages pour page {Page}, size {Size}.", pointages.Count, page, size);
        return Ok(new
        {
            Pointages = pointages.Select(MapToDto),
            TotalCount = total,
            Page = page,
            Size = size
        });
    }

    [HttpGet("by-date/{date}")]
    public async Task<IActionResult> GetByDate([FromRoute] DateOnly date)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
        var isAdmin = User.IsInRole("Admin");

        var query = _unitOfWork.GetDbContext().Pointages.AsNoTracking().Where(p => p.Date == date);
        if (!isAdmin)
            query = query.Where(p => p.PersonneId == userId);

        var pointages = await query.OrderBy(p => p.HeureDebut).ToListAsync();
        _logger.LogInformation("GetByDate retourné {Count} pointages pour la date {Date}.", pointages.Count, date);
        return Ok(new
        {
            Pointages = pointages.Select(MapToDto),
            TotalCount = pointages.Count
        });
    }

    [HttpGet("today")]
    public async Task<IActionResult> GetToday()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return await GetByDate(today);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePointageDto dto)
    {
        if (!ModelState.IsValid)
        {
            _logger.LogWarning("Validation échouée pour CreatePointageDto : {Errors}", string.Join(", ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            return BadRequest(ModelState);
        }

        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
        var isAdmin = User.IsInRole("Admin");

        var pointage = new Pointage
        {
            Id = Guid.NewGuid(),
            PersonneId = isAdmin && dto.PersonneId.HasValue ? dto.PersonneId.Value : userId,
            ProjetId = dto.ProjetId,
            TacheId = dto.TacheId,
            Date = dto.Date,
            HeureDebut = dto.HeureDebut,
            HeureFin = dto.HeureFin,
            Description = dto.Description,
            Source = "Manual"
        };

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var calculResult = await _pointageService.CalculerEtCompleterPointageAsync(pointage);
            if (!calculResult.IsValid)
            {
                _logger.LogWarning("Erreur de calcul pour pointage : {Errors}", string.Join(", ", calculResult.Errors));
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(calculResult.Errors);
            }

            var validation = await _pointageService.ValiderPointageAsync(pointage);
            if (!validation.IsValid)
            {
                _logger.LogWarning("Validation échouée pour pointage : {Errors}", string.Join(", ", validation.Errors));
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(validation.Errors);
            }

            _unitOfWork.GetDbContext().Pointages.Add(pointage);
            _unitOfWork.GetDbContext().AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Action = "CreatePointage",
                Timestamp = DateTime.UtcNow,
                Details = $"Pointage créé avec ID {pointage.Id} pour personne {pointage.PersonneId}"
            });

            await _unitOfWork.CommitTransactionAsync();
            _logger.LogInformation("Pointage créé avec ID {PointageId} pour personne {PersonneId}.", pointage.Id, pointage.PersonneId);
            return CreatedAtAction(nameof(GetById), new { id = pointage.Id }, MapToDto(pointage));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création du pointage pour personne {PersonneId}.", pointage.PersonneId);
            await _unitOfWork.RollbackTransactionAsync();
            return StatusCode(500, "Une erreur est survenue lors de la création du pointage.");
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var pointage = await _unitOfWork.GetDbContext().Pointages.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (pointage == null)
        {
            _logger.LogWarning("Pointage non trouvé pour ID {PointageId}.", id);
            return NotFound("Pointage non trouvé.");
        }

        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin && pointage.PersonneId != userId)
        {
            _logger.LogWarning("Accès non autorisé au pointage {PointageId} par utilisateur {UserId}.", id, userId);
            return Forbid();
        }

        return Ok(MapToDto(pointage));
    }

    private PointageDto MapToDto(Pointage p)
    {
        return new PointageDto
        {
            Id = p.Id,
            PersonneId = p.PersonneId,
            ProjetId = p.ProjetId,
            TacheId = p.TacheId,
            Date = p.Date,
            HeureDebut = p.HeureDebut,
            HeureFin = p.HeureFin,
            Duree = p.Duree,
            MontantPersonne = p.MontantPersonne,
            Description = p.Description,
            Mois = p.Mois,
            DateCreation = p.DateCreation,
            Source = p.Source
        };
    }
}