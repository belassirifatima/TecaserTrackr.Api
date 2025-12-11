using System.ComponentModel.DataAnnotations;

namespace TecaserTrackr.Api.Models.Auth;

public class ResetPasswordModel
{
    [Required(ErrorMessage = "L'email est requis.")]
    [EmailAddress(ErrorMessage = "Format d'email invalide.")]
    public string Email { get; set; }=string.Empty;

    [Required(ErrorMessage = "Le token est requis.")]
    public string Token { get; set; }=string.Empty;

    [Required(ErrorMessage = "Le nouveau mot de passe est requis.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Le nouveau mot de passe doit contenir entre 8 et 100 caractères.")]
    public string NewPassword { get; set; }=string.Empty;
}