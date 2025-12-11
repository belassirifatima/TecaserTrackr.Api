using FluentValidation;
using Microsoft.AspNetCore.Identity;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Models;
using TecaserTrackr.Api.Controllers;

namespace TecaserTrackr.Api.Validators;

public class UpdatePersonneDtoValidator : AbstractValidator<UpdatePersonneDto>
{
    public UpdatePersonneDtoValidator(UserManager<Personne> userManager)
    {
        RuleFor(dto => dto.Email)
            .NotEmpty().WithErrorCode("INVALID_EMAIL").WithMessage("Email obligatoire.")
            .EmailAddress().WithErrorCode("INVALID_EMAIL_FORMAT").WithMessage("Email invalide.");

        RuleFor(dto => dto.Nom)
            .NotEmpty().WithErrorCode("INVALID_NOM").WithMessage("Nom obligatoire.");

        RuleFor(dto => dto.Prenom)
            .NotEmpty().WithErrorCode("INVALID_PRENOM").WithMessage("Prénom obligatoire.");

        RuleFor(dto => dto.TauxHorairePersonne)
            .GreaterThan(0).WithErrorCode("INVALID_TAUX_HORAIRE").WithMessage("Taux horaire doit être positif.");

        RuleFor(dto => dto.Role)
            .Must(role => role == null || role == "Admin" || role == "User").WithErrorCode("INVALID_ROLE_VALUE")
            .WithMessage("Rôle invalide. Valeurs attendues : Admin, User.");
    }
}