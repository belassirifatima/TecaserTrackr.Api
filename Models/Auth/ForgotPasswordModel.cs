using System.ComponentModel.DataAnnotations;

namespace TecaserTrackr.Api.Models.Auth;
public class ForgotPasswordModel
{
    [Required(ErrorMessage = "L'email est requis.")]
    [EmailAddress(ErrorMessage = "Format d'email invalide.")]
    public string Email { get; set; }=string.Empty;
}