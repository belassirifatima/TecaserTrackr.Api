using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Interfaces;
using TecaserTrackr.Api.Models;
using TecaserTrackr.Api.Services;

namespace TecaserTrackr.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
//[Authorize]
public class AffectationsController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AffectationService _affectationService;

    public AffectationsController(IUnitOfWork unitOfWork, AffectationService affectationService)
    {
        _unitOfWork = unitOfWork;
        _affectationService = affectationService;
    }

    [HttpGet("\"projet/{projetId}\"")]
    public async Task<IActionResult> GetByProjet(Guid projetId, [FromQuery] int page = 1, [FromQuery] int size = 50)
    {
        var totalCount = await _unitOfWork.GetDbContext().Affectations.AsNoTracking().CountAsync(a => a.ProjetId == projetId);
        var affectations = await _unitOfWork.GetDbContext().Affectations.AsNoTracking()
            .Where(a => a.ProjetId == projetId)
            .Select(a => new AffectationDto
            {
                Id = a.Id,
                PersonneId = a.PersonneId,
                ProjetId = a.ProjetId,
                DateAffectation = a.DateAffectation
            })
            .OrderBy(a => a.DateAffectation)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync();

        return Ok(new { Data = affectations, TotalCount = totalCount, Page = page, Size = size });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAffectationDto dto)
    {
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var affectation = new Affectation
            {
                PersonneId = dto.PersonneId,
                ProjetId = dto.ProjetId,
                DateAffectation = DateTime.UtcNow
            };

            var validation = await _affectationService.ValidateAffectationAsync(affectation);
            if (!validation.IsValid)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(validation.ErrorCodes.Select(e => new ErrorResponse { Code = e.Key, Message = e.Value }));
            }

            _unitOfWork.GetDbContext().Affectations.Add(affectation);
            await _unitOfWork.CommitTransactionAsync();

            var fullAffectation = await _unitOfWork.GetDbContext().Affectations.AsNoTracking()
                .Select(a => new AffectationDto
                {
                    Id = a.Id,
                    PersonneId = a.PersonneId,
                    ProjetId = a.ProjetId,
                    DateAffectation = a.DateAffectation
                })
                .FirstAsync(a => a.Id == affectation.Id);

            return CreatedAtAction(nameof(GetById), new { id = affectation.Id }, fullAffectation);
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync();
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors de la création de l'affectation." } });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var affectation = await _unitOfWork.GetDbContext().Affectations.AsNoTracking()
            .Select(a => new AffectationDto
            {
                Id = a.Id,
                PersonneId = a.PersonneId,
                ProjetId = a.ProjetId,
                DateAffectation = a.DateAffectation
            })
            .FirstOrDefaultAsync(a => a.Id == id);

        if (affectation == null)
            return NotFound(new[] { new ErrorResponse { Code = "AFFECTATION_NOT_FOUND", Message = "Affectation non trouvée." } });

        return Ok(affectation);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var affectation = await _unitOfWork.GetDbContext().Affectations
                .FirstOrDefaultAsync(a => a.Id == id);

            if (affectation == null)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return NotFound(new[] { new ErrorResponse { Code = "AFFECTATION_NOT_FOUND", Message = "Affectation non trouvée." } });
            }

            var hasPointages = await _unitOfWork.GetDbContext().Pointages
                .AnyAsync(p => p.PersonneId == affectation.PersonneId && p.ProjetId == affectation.ProjetId);

            if (hasPointages)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(new[] { new ErrorResponse { Code = "AFFECTATION_HAS_POINTAGES", Message = "Impossible de supprimer une affectation avec des pointages associés." } });
            }

            _unitOfWork.GetDbContext().Affectations.Remove(affectation);
            await _unitOfWork.CommitTransactionAsync();
            return NoContent();
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync();
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors de la suppression de l'affectation." } });
        }
    }
}

// DTOs (inchangés)
public class AffectationDto
{
    public Guid Id { get; set; }
    public Guid PersonneId { get; set; }
    public Guid ProjetId { get; set; }
    public DateTime DateAffectation { get; set; }
}

public class CreateAffectationDto
{
    public Guid PersonneId { get; set; }
    public Guid ProjetId { get; set; }
}