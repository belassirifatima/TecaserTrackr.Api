using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace TecaserTrackr.Api.Models;

public class Personne : IdentityUser<Guid>
{   
    
        public Personne()
        {
            DateCreation = DateTime.UtcNow; 
        }
    
        public DateTime DateCreation { get; set; }
    
    [Required]
    [MaxLength(100)] 
    public string Nom { get; set; } = string.Empty;
    [Required]
    [MaxLength(100)] 
    public string Prenom { get; set; }= string.Empty;
    [MaxLength(100)] 
    public string Fonction { get; set; }= string.Empty;
    
    [Range(0, 100000)] 
    public decimal TauxHorairePersonne { get; set; }
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; } = true;
    public DateTime? LastPasswordResetRequest { get; set; }


    // Relations
    public ICollection<Pointage> Pointages { get; set; } = new List<Pointage>();
    public ICollection<Affectation> Affectations { get; set; } = new List<Affectation>();
}