using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Interfaces;
using TecaserTrackr.Api.Models;

namespace TecaserTrackr.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
//[Authorize]
public class TachesController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public TachesController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet("by-projet/{projetId:guid}")]
    public async Task<IActionResult> GetByProjet(Guid projetId, [FromQuery] int page = 1, [FromQuery] int size = 50)
    {
        var totalCount = await _unitOfWork.GetDbContext().Taches.AsNoTracking().CountAsync(t => t.ProjetId == projetId);
        var taches = await _unitOfWork.GetDbContext().Taches.AsNoTracking()
            .Where(t => t.ProjetId == projetId)
            .Select(t => new TacheDto
            {
                Id = t.Id,
                Nom = t.Nom,
                Description = t.Description,
                ProjetId = t.ProjetId
            })
            .OrderBy(t => t.Nom)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync();

        return Ok(new { Data = taches, TotalCount = totalCount, Page = page, Size = size });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTacheDto dto)
    {
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var tache = new Tache
            {
                Nom = dto.Nom,
                Description = dto.Description,
                ProjetId = dto.ProjetId,
                DateCreation = DateTime.UtcNow
            };

            _unitOfWork.GetDbContext().Taches.Add(tache);
            await _unitOfWork.CommitTransactionAsync();
            return CreatedAtAction(nameof(GetById), new { id = tache.Id }, MapToDto(tache));
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync();
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors de la création de la tâche." } });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var tache = await _unitOfWork.GetDbContext().Taches.AsNoTracking()
            .Select(t => new TacheDto
            {
                Id = t.Id,
                Nom = t.Nom,
                Description = t.Description,
                ProjetId = t.ProjetId
            })
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tache == null)
            return NotFound(new[] { new ErrorResponse { Code = "TACHE_NOT_FOUND", Message = "Tâche non trouvée." } });

        return Ok(tache);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTacheDto dto)
    {
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var tache = await _unitOfWork.GetDbContext().Taches.FirstOrDefaultAsync(t => t.Id == id);
            if (tache == null)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return NotFound(new[] { new ErrorResponse { Code = "TACHE_NOT_FOUND", Message = "Tâche non trouvée." } });
            }

            if (tache.Nom != dto.Nom && await _unitOfWork.GetDbContext().Taches.AnyAsync(t => t.ProjetId == tache.ProjetId && t.Nom == dto.Nom))
            {
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(new[] { new ErrorResponse { Code = "TACHE_EXISTS", Message = "Nouveau nom de tâche déjà existant pour ce projet." } });
            }

            tache.Nom = dto.Nom;
            tache.Description = dto.Description;
            await _unitOfWork.CommitTransactionAsync();
            return Ok(MapToDto(tache));
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync();
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors de la mise à jour de la tâche." } });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var tache = await _unitOfWork.GetDbContext().Taches.FirstOrDefaultAsync(t => t.Id == id);
            if (tache == null)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return NotFound(new[] { new ErrorResponse { Code = "TACHE_NOT_FOUND", Message = "Tâche non trouvée." } });
            }

            if (await _unitOfWork.GetDbContext().Pointages.AnyAsync(p => p.TacheId == id))
            {
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(new[] { new ErrorResponse { Code = "TACHE_HAS_POINTAGES", Message = "Impossible de supprimer une tâche avec des pointages associés." } });
            }

            _unitOfWork.GetDbContext().Taches.Remove(tache);
            await _unitOfWork.CommitTransactionAsync();
            return NoContent();
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync();
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors de la suppression de la tâche." } });
        }
    }

    private TacheDto MapToDto(Tache t)
    {
        return new TacheDto
        {
            Id = t.Id,
            Nom = t.Nom,
            Description = t.Description,
            ProjetId = t.ProjetId
        };
    }
}

public class TacheDto
{
    public Guid Id { get; set; }
    public string Nom { get; set; }
    public string? Description { get; set; }
    public Guid ProjetId { get; set; }
}

public class CreateTacheDto
{
    public string Nom { get; set; }
    public string? Description { get; set; }
    public Guid ProjetId { get; set; }
}

public class UpdateTacheDto
{
    public string Nom { get; set; }
    public string? Description { get; set; }
}