using FluentValidation;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Models;
using TecaserTrackr.Api.Controllers;

namespace TecaserTrackr.Api.Validators;

public class UpdateTacheDtoValidator : AbstractValidator<UpdateTacheDto>
{
    public UpdateTacheDtoValidator(ApplicationDbContext context)
    {
        RuleFor(dto => dto.Nom)
            .NotEmpty().WithErrorCode("INVALID_NOM").WithMessage("Nom obligatoire.")
            .MaximumLength(200).WithErrorCode("NOM_TOO_LONG").WithMessage("Nom ne peut pas dépasser 200 caractères.");
    }
}