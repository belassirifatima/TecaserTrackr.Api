using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Interfaces;
using TecaserTrackr.Api.Models;
using TecaserTrackr.Api.Validators;
using Microsoft.AspNetCore.Mvc;

namespace TecaserTrackr.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
//[Authorize(Roles = "Admin")]
public class ProjetsController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateProjetDto> _validator;

    public ProjetsController(IUnitOfWork unitOfWork, IValidator<CreateProjetDto> validator)
    {
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? nom, [FromQuery] string? code, [FromQuery] DateOnly? dateDebut, [FromQuery] int page = 1, [FromQuery] int size = 10)
    {
        var query = _unitOfWork.GetDbContext().Projets.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(nom))
            query = query.Where(p => p.Nom.Contains(nom));
        if (!string.IsNullOrWhiteSpace(code))
            query = query.Where(p => p.CodeProjet.Contains(code));
        if (dateDebut.HasValue)
            query = query.Where(p => p.DateDebut >= dateDebut.Value);

        var total = await query.CountAsync();
        var projets = await query.OrderBy(p => p.Nom)
            .Select(p => new ProjetDto
            {
                Id = p.Id,
                CodeProjet = p.CodeProjet,
                Nom = p.Nom,
                Description = p.Description,
                HeuresPrevues = p.HeuresPrevues,
                Status = p.Status,
                DateDebut = p.DateDebut,
                DateFin = p.DateFin,
                TauxHoraireProjet = p.TauxHoraireProjet
            })
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync();

        return Ok(new { Projets = projets, TotalCount = total });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProjetDto dto)
    {
        var validationResult = await _validator.ValidateAsync(dto);
        
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            return BadRequest(new { Errors = errors });
        }

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var projet = new Projet
            {
                Id = Guid.NewGuid(),
                CodeProjet = dto.CodeProjet,
                Nom = dto.Nom,
                Description = dto.Description,
                HeuresPrevues = dto.HeuresPrevues,
                Status = dto.Status,
                DateDebut = dto.DateDebut,
                DateFin = dto.DateFin,
                TauxHoraireProjet = dto.TauxHoraireProjet,
                DateCreation = DateTime.UtcNow
            };

            _unitOfWork.GetDbContext().Projets.Add(projet);

            foreach (var tacheNom in dto.TachesNoms ?? new List<string>())
            {
                if (!string.IsNullOrWhiteSpace(tacheNom))
                {
                    var tache = new Tache
                    {
                        Id = Guid.NewGuid(),
                        Nom = tacheNom,
                        ProjetId = projet.Id,
                        DateCreation = DateTime.UtcNow
                    };
                    _unitOfWork.GetDbContext().Taches.Add(tache);
                }
            }

            await _unitOfWork.CommitTransactionAsync();
            return CreatedAtAction(nameof(GetById), new { id = projet.Id }, MapToDto(projet));
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync();
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors de la création du projet." } });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var projet = await _unitOfWork.GetDbContext().Projets.AsNoTracking()
            .Select(p => new ProjetDto
            {
                Id = p.Id,
                CodeProjet = p.CodeProjet,
                Nom = p.Nom,
                Description = p.Description,
                HeuresPrevues = p.HeuresPrevues,
                Status = p.Status,
                DateDebut = p.DateDebut,
                DateFin = p.DateFin,
                TauxHoraireProjet = p.TauxHoraireProjet
            })
            .FirstOrDefaultAsync(p => p.Id == id);

        if (projet == null)
            return NotFound(new[] { new ErrorResponse { Code = "PROJET_NOT_FOUND", Message = "Projet non trouvé." } });

        return Ok(projet);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProjetDto dto)
    {
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var projet = await _unitOfWork.GetDbContext().Projets.FirstOrDefaultAsync(p => p.Id == id);
            if (projet == null)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return NotFound(new[] { new ErrorResponse { Code = "PROJET_NOT_FOUND", Message = "Projet non trouvé." } });
            }

            if (dto.CodeProjet != projet.CodeProjet && await _unitOfWork.GetDbContext().Projets.AnyAsync(p => p.CodeProjet == dto.CodeProjet))
            {
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(new[] { new ErrorResponse { Code = "CODE_PROJET_EXISTS", Message = "CodeProjet déjà existant." } });
            }

            projet.Nom = dto.Nom;
            projet.Description = dto.Description;
            projet.HeuresPrevues = dto.HeuresPrevues;
            projet.Status = dto.Status;
            projet.DateDebut = dto.DateDebut;
            projet.DateFin = dto.DateFin;
            projet.TauxHoraireProjet = dto.TauxHoraireProjet;
            projet.CodeProjet = dto.CodeProjet;

            await _unitOfWork.CommitTransactionAsync();
            return Ok(MapToDto(projet));
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync();
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors de la mise à jour du projet." } });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var projet = await _unitOfWork.GetDbContext().Projets.FirstOrDefaultAsync(p => p.Id == id);
            if (projet == null)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return NotFound(new[] { new ErrorResponse { Code = "PROJET_NOT_FOUND", Message = "Projet non trouvé." } });
            }

            var hasPointages = await _unitOfWork.GetDbContext().Pointages.AnyAsync(p => p.ProjetId == id);
            var hasAffectations = await _unitOfWork.GetDbContext().Affectations.AnyAsync(a => a.ProjetId == id);
            if (hasPointages || hasAffectations)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(new[] { new ErrorResponse { Code = "PROJET_HAS_DEPENDENCIES", Message = "Projet lié à des pointages ou affectations. Impossible de supprimer." } });
            }

            _unitOfWork.GetDbContext().Projets.Remove(projet);
            await _unitOfWork.CommitTransactionAsync();
            return NoContent();
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync();
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors de la suppression du projet." } });
        }
    }

    private ProjetDto MapToDto(Projet p)
    {
        return new ProjetDto
        {
            Id = p.Id,
            CodeProjet = p.CodeProjet,
            Nom = p.Nom,
            Description = p.Description,
            HeuresPrevues = p.HeuresPrevues,
            Status = p.Status,
            DateDebut = p.DateDebut,
            DateFin = p.DateFin,
            TauxHoraireProjet = p.TauxHoraireProjet
        };
    }
}

public class ProjetDto
{
    public Guid Id { get; set; }
    public string CodeProjet { get; set; }
    public string Nom { get; set; }
    public string? Description { get; set; }
    public decimal HeuresPrevues { get; set; }
    public ProjetStatus Status { get; set; }
    public DateOnly DateDebut { get; set; }
    public DateOnly DateFin { get; set; }
    public decimal TauxHoraireProjet { get; set; }
}

public class CreateProjetDto
{
    public string CodeProjet { get; set; }
    public string Nom { get; set; }
    public string? Description { get; set; }
    public decimal HeuresPrevues { get; set; }
    public ProjetStatus Status { get; set; }
    public DateOnly DateDebut { get; set; }
    public DateOnly DateFin { get; set; }
    public decimal TauxHoraireProjet { get; set; }
    public List<string> TachesNoms { get; set; } = new List<string>();
}

public class UpdateProjetDto
{
    public string CodeProjet { get; set; }
    public string Nom { get; set; }
    public string? Description { get; set; }
    public decimal HeuresPrevues { get; set; }
    public ProjetStatus Status { get; set; }
    public DateOnly DateDebut { get; set; }
    public DateOnly DateFin { get; set; }
    public decimal TauxHoraireProjet { get; set; }
}