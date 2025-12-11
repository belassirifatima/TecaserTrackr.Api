using Microsoft.EntityFrameworkCore;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Interfaces;
using TecaserTrackr.Api.Models;

namespace TecaserTrackr.Api.Services;

public class AffectationService
{
    private readonly IUnitOfWork _unitOfWork;

    public AffectationService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ValidationResult> ValidateAffectationAsync(Affectation affectation)
    {
        var errors = new List<(string Code, string Message)>();

        var personneExists = await _unitOfWork.GetDbContext().Users.AnyAsync(p => p.Id == affectation.PersonneId);
        if (!personneExists)
            errors.Add(("PERSONNE_NOT_FOUND", "Personne non trouvée."));

        var projetExists = await _unitOfWork.GetDbContext().Projets.AnyAsync(p => p.Id == affectation.ProjetId);
        if (!projetExists)
            errors.Add(("PROJET_NOT_FOUND", "Projet non trouvé."));

        var affectationExists = await _unitOfWork.GetDbContext().Affectations
            .AnyAsync(a => a.PersonneId == affectation.PersonneId && a.ProjetId == affectation.ProjetId);
        if (affectationExists)
            errors.Add(("AFFECTATION_EXISTS", "Affectation déjà existante."));

        return new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors.Select(e => e.Message).ToList(),
            ErrorCodes = errors.ToDictionary(e => e.Code, e => e.Message)
        };
    }
    
}

