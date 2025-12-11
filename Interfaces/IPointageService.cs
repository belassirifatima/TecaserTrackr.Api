using TecaserTrackr.Api.Models;

namespace TecaserTrackr.Api.Interfaces;

public interface IPointageService
{
    Task<ValidationResult> CalculerEtCompleterPointageAsync(Pointage pointage);
    Task<ValidationResult> ValiderPointageAsync(Pointage pointage);
    decimal CalculerMontant(decimal duree, decimal taux);
}
