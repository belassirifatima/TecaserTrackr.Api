// Models/ValidationResult.cs
namespace TecaserTrackr.Api.Models;

public class ValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public Dictionary<string, string> ErrorCodes { get; set; } = new();
    public decimal Value { get; set; } // Pour durée, montant, etc.
}