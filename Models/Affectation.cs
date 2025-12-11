namespace TecaserTrackr.Api.Models;

public class Affectation
{
    
        public Affectation()
        {
            DateAffectation = DateTime.UtcNow; //  Utilise UtcNow, pas Now!
        }
    
        public DateTime DateAffectation { get; set; }
    
    public Guid Id { get; set; }
    public Guid PersonneId { get; set; }
    public Guid ProjetId { get; set; }

    // Relations
    public Personne Personne { get; set; }= null!;
    public Projet Projet { get; set; }= null!;
}