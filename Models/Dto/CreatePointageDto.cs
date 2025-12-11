using System;
using System.ComponentModel.DataAnnotations;

namespace TecaserTrackr.Api.Models.Dto
{
    public class CreatePointageDto
    {
        public Guid? PersonneId { get; set; } // facultatif pour Admins
        [Required]
        public Guid ProjetId { get; set; }
        [Required]


        public Guid TacheId { get; set; }

        [Required]
        public DateOnly Date { get; set; }

        [Required]
        public TimeOnly HeureDebut { get; set; }

        [Required]
        public TimeOnly HeureFin { get; set; }

        [MaxLength(500)]
        public string? Description { get; set; }
    }
}