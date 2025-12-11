using System.ComponentModel.DataAnnotations;

namespace TecaserTrackr.Api.Models;

public class Tache
{
    public Tache()
    {
        DateCreation = DateTime.UtcNow; // ⚠️ Utilise UtcNow, pas Now!
    }
    
    public DateTime DateCreation { get; set; }
    public Guid Id { get; set; }
    [MaxLength(100)] 
    public string Nom { get; set; }= string.Empty;
    [MaxLength(500)] 
    public string? Description { get; set; }
    public Guid ProjetId { get; set; }

    // Relations
    public Projet Projet { get; set; }= null!;
    public ICollection<Pointage> Pointages { get; set; } = new List<Pointage>();
}