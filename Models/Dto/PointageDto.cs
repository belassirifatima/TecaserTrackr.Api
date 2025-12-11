using System;
using System.ComponentModel.DataAnnotations;

namespace TecaserTrackr.Api.Models.Dto
{
    public class PointageDto
    {
        public Guid Id { get; set; }
        public Guid PersonneId { get; set; }
        public Guid ProjetId { get; set; }
        public Guid? TacheId { get; set; }
        public DateOnly Date { get; set; }
        public TimeOnly HeureDebut { get; set; }
        public TimeOnly HeureFin { get; set; }
        
        [Range(0, 24, ErrorMessage = "La durée doit être comprise entre 0 et 24 heures.")]

        public decimal Duree { get; set; }
        public decimal MontantPersonne { get; set; }
        public string? Description { get; set; }
        public string? Mois { get; set; }
        public DateTime DateCreation { get; set; }
        public string? Source { get; set; }
    }
}