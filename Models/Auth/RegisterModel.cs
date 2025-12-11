namespace TecaserTrackr.Api.Models.Auth;

public class RegisterModel
{
    public string Nom { get; set; }=string.Empty;
    public string Prenom { get; set; }=string.Empty;
    public string Fonction { get; set; }=string.Empty;
    public decimal TauxHorairePersonne { get; set; }
    public string Email { get; set; }=string.Empty;
    public string Role { get; set; }=string.Empty;
}