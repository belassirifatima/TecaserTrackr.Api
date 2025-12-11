using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TecaserTrackr.Api.Controllers;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Validators;

namespace TecaserTrackr.Api.Validators;

public class CreateProjetDtoValidator : AbstractValidator<CreateProjetDto>
{
    public CreateProjetDtoValidator(ApplicationDbContext context)
    {
        RuleFor(dto => dto.Nom)
            .NotEmpty().WithErrorCode("INVALID_NOM").WithMessage("Nom obligatoire.")
            .MaximumLength(200).WithErrorCode("NOM_TOO_LONG").WithMessage("Nom ne peut pas dépasser 200 caractères.");

        RuleFor(dto => dto.CodeProjet)
            .NotEmpty().WithErrorCode("INVALID_CODE_PROJET").WithMessage("CodeProjet obligatoire.")
            .MustAsync(async (code, cancellation) => !await context.Projets.AnyAsync(p => p.CodeProjet == code, cancellation))
            .WithErrorCode("CODE_PROJET_EXISTS").WithMessage("CodeProjet déjà existant.");

        RuleFor(dto => dto.DateDebut)
            .LessThan(dto => dto.DateFin).WithErrorCode("INVALID_DATES").WithMessage("Date début doit être avant date fin.");

        RuleFor(dto => dto.Status)
            .IsInEnum().WithErrorCode("INVALID_STATUS").WithMessage("Status invalide.");

        RuleFor(dto => dto.HeuresPrevues)
            .GreaterThanOrEqualTo(0).WithErrorCode("INVALID_HEURES_PREVUES").WithMessage("Heures prévues doivent être positives.");

        RuleFor(dto => dto.TauxHoraireProjet)
            .GreaterThanOrEqualTo(0).WithErrorCode("INVALID_TAUX_HORAIRE").WithMessage("Taux horaire doit être positif.");
    }
}