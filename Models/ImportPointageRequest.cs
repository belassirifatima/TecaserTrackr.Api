
using System.ComponentModel.DataAnnotations;

namespace TecaserTrackr.Api.Models
{
    public class ImportPointageRequest
    {
        [Required]
        public IFormFile? File { get; set; }

        public Guid? TargetPersonneId { get; set; }
    }
}
