using Microsoft.EntityFrameworkCore;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Interfaces;
using TecaserTrackr.Api.Models;

namespace TecaserTrackr.Api.Services;

public class PointageService: IPointageService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<PointageService> _logger;
    //private readonly IPointageService _pointageService;
    public PointageService(IUnitOfWork unitOfWork, ILogger<PointageService> logger)
    {
        _unitOfWork = unitOfWork;
        //_pointageService = pointageService;
        _logger = logger;
    }

    /*public PointageService(IUnitOfWork unitOfWork, ILogger<PointageService> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }*/

    public ValidationResult CalculerDuree(TimeOnly debut, TimeOnly fin)
    {
        var errors = new List<(string Code, string Message)>();
        var diff = fin.ToTimeSpan() - debut.ToTimeSpan();
        var heures = (decimal)diff.TotalHours;

        if (heures <= 0)
            errors.Add(("INVALID_TIME", "Heure de fin doit être après heure de début."));
        if (heures < 0.25m)
            errors.Add(("MIN_DURATION", "Durée minimale de 15 minutes requise."));

        return new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors.Select(e => e.Message).ToList(),
            ErrorCodes = errors.ToDictionary(e => e.Code, e => e.Message),
            Value = Math.Round(heures, 2)
        };
    }

    public decimal CalculerMontant(decimal duree, decimal tauxPersonne)
    {
        return Math.Round(duree * tauxPersonne, 2);
    }

    public async Task<ValidationResult> ValiderPointageAsync(Pointage pointage)
    {
        var errors = new List<(string Code, string Message)>();

        var projetExists = await _unitOfWork.GetDbContext().Projets.AnyAsync(p => p.Id == pointage.ProjetId);
        if (!projetExists)
        {
            errors.Add(("PROJECT_NOT_FOUND", "Projet non trouvé."));
            return new ValidationResult
            {
                IsValid = false,
                Errors = errors.Select(e => e.Message).ToList(),
                ErrorCodes = errors.ToDictionary(e => e.Code, e => e.Message)
            };
        }

        var projet = await _unitOfWork.GetDbContext().Projets.AsNoTracking()
            .Select(p => new {p.Id, p.Status, HasAffectation = p.Affectations.Any(a => a.PersonneId == pointage.PersonneId), HasTache = p.Taches.Any(t => t.Id == pointage.TacheId) })
            .FirstOrDefaultAsync(p => p.Id == pointage.ProjetId);

        if (projet == null)
        {
            errors.Add(("PROJECT_NOT_FOUND", "Projet non trouvé."));
        }
        else
        {
            if (projet.Status == ProjetStatus.Termine)
                errors.Add(("PROJECT_TERMINATED", "Impossible de pointer sur un projet terminé."));
            if (!projet.HasAffectation)
                errors.Add(("NO_AFFECTATION", "Vous n'êtes pas affecté à ce projet."));
            if (!projet.HasTache)
                errors.Add(("INVALID_TACHE", "Tâche non valide pour ce projet."));
        }

        return new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors.Select(e => e.Message).ToList(),
            ErrorCodes = errors.ToDictionary(e => e.Code, e => e.Message)
        };
    }

    public async Task<ValidationResult> CalculerEtCompleterPointageAsync(Pointage pointage)
    {
        var errors = new List<(string Code, string Message)>();

        var personne = await _unitOfWork.GetDbContext().Users.AsNoTracking()
            .Select(u => new { u.Id, u.TauxHorairePersonne })
            .FirstOrDefaultAsync(u => u.Id == pointage.PersonneId);
        if (personne == null)
        {
            errors.Add(("PERSON_NOT_FOUND", "Personne introuvable."));
            _logger.LogWarning("Personne introuvable pour ID {PersonneId} lors du calcul du pointage.", pointage.PersonneId);
            return new ValidationResult
            {
                IsValid = false,
                Errors = errors.Select(e => e.Message).ToList(),
                ErrorCodes = errors.ToDictionary(e => e.Code, e => e.Message)
            };
        }

        var dureeResult = CalculerDuree(pointage.HeureDebut, pointage.HeureFin);
        if (!dureeResult.IsValid)
        {
            _logger.LogWarning("Erreur de calcul de durée pour pointage : {Errors}", string.Join(", ", dureeResult.Errors));
            return dureeResult;
        }

        pointage.Duree = dureeResult.Value;
        pointage.TauxHoraireSnapshot = personne.TauxHorairePersonne;
        pointage.MontantPersonne = CalculerMontant(pointage.Duree, personne.TauxHorairePersonne);

        _logger.LogInformation("Pointage calculé pour ID {PointageId}: Durée={Duree}, TauxHoraireSnapshot={Taux}, Montant={Montant}.",
            pointage.Id, pointage.Duree, pointage.TauxHoraireSnapshot, pointage.MontantPersonne);

        return new ValidationResult { IsValid = true };
    }
    

}