using System.ComponentModel.DataAnnotations;
namespace TecaserTrackr.Api.Models;

public enum ProjetStatus
{
    EnCours,
    Termine
}

public class Projet
{
    public Projet()
    {
        DateCreation = DateTime.UtcNow; // ⚠️ Utilise UtcNow, pas Now!
    }
    public Guid Id { get; set; }
    [Required]
    
    [MaxLength(50)] 
    public string CodeProjet { get; set; }= string.Empty;
    [Required]
    [MaxLength(200)]
    public string Nom { get; set; }= string.Empty;
    [MaxLength(1000)]
    public string? Description { get; set; }
     
    [Range(0, 100000)]
    public decimal HeuresPrevues { get; set; }
       
    public DateTime DateCreation { get; set; }
    public ProjetStatus Status { get; set; } = ProjetStatus.EnCours;
    public DateOnly DateDebut { get; set; }
    public DateOnly DateFin { get; set; }
    [Range(0, 100000)]
    public decimal TauxHoraireProjet { get; set; }

    // Relations
    public ICollection<Tache> Taches { get; set; } = new List<Tache>();
    public ICollection<Pointage> Pointages { get; set; } = new List<Pointage>();
    public ICollection<Affectation> Affectations { get; set; } = new List<Affectation>();
}