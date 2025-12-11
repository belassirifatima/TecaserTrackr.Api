using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TecaserTrackr.Api.Models;

public class Pointage
{
    public Pointage()
    {
        DateCreation = DateTime.UtcNow;
    }

    public Guid Id { get; set; }
    [Required]
    public Guid PersonneId { get; set; }
    [Required]
    public Guid ProjetId { get; set; }
    [Required]
    public Guid TacheId { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly HeureDebut { get; set; }
    public TimeOnly HeureFin { get; set; }
    [Range(0, 24, ErrorMessage = "La durée doit être comprise entre 0 et 24 heures.")]
    public decimal Duree { get; set; }
    [Range(0, 10000, ErrorMessage = "Le taux horaire doit être compris entre 0 et 10000.")]
    public decimal TauxHoraireSnapshot { get; set; }
    [Range(0, 1000000, ErrorMessage = "Le montant doit être compris entre 0 et 1000000.")]
    public decimal MontantPersonne { get; set; }
    [MaxLength(500, ErrorMessage = "La description ne peut pas dépasser 500 caractères.")]
    public string? Description { get; set; }
    [NotMapped]
    public string Mois => Date.ToString("yyyy-MM");
    [MaxLength(50)]
    public string Source { get; set; } ="Manual";
    public DateTime DateCreation { get; set; }

    // Relations
    public Personne Personne { get; set; } = null!;
    public Projet Projet { get; set; } = null!;
    public Tache Tache { get; set; } = null!;
}
   