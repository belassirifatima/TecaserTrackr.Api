using System.ComponentModel.DataAnnotations;

namespace TecaserTrackr.Api.Models;



    public class AuditLog
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        
        [MaxLength(200)]
        public string Action { get; set; }=string.Empty;

        public DateTime Timestamp { get; set; }
        
        [MaxLength(2000)] 
        public string Details { get; set; }=string.Empty;
    }
