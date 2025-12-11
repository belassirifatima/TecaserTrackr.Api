using System.ComponentModel.DataAnnotations;
namespace TecaserTrackr.Api.Models.Auth;


public class ChangePasswordModel
{
    [Required(ErrorMessage = "L'ancien mot de passe est requis.")]
    public string OldPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le nouveau mot de passe est requis.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Le nouveau mot de passe doit contenir entre 8 et 100 caractères.")]
    public string NewPassword { get; set; }= string.Empty;
}