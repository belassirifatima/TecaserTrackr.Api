// Validators/CreateAffectationDtoValidator.cs
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Models;
using TecaserTrackr.Api.Controllers;
namespace TecaserTrackr.Api.Validators;

public class CreateAffectationDtoValidator : AbstractValidator<CreateAffectationDto>
{
    public CreateAffectationDtoValidator(ApplicationDbContext context)
    {
        RuleFor(dto => dto.PersonneId)
            .NotEmpty().WithErrorCode("INVALID_PERSONNE_ID").WithMessage("PersonneId est requis.")
            .MustAsync(async (id, cancellation) => await context.Users.AnyAsync(p => p.Id == id, cancellation))
            .WithErrorCode("PERSONNE_NOT_FOUND").WithMessage("Personne non trouvée.");

        RuleFor(dto => dto.ProjetId)
            .NotEmpty().WithErrorCode("INVALID_PROJET_ID").WithMessage("ProjetId est requis.")
            .MustAsync(async (id, cancellation) => await context.Projets.AnyAsync(p => p.Id == id, cancellation))
            .WithErrorCode("PROJET_NOT_FOUND").WithMessage("Projet non trouvé.");

        RuleFor(dto => dto)
            .MustAsync(async (dto, cancellation) =>
                !await context.Affectations.AnyAsync(a => a.PersonneId == dto.PersonneId && a.ProjetId == dto.ProjetId, cancellation))
            .WithErrorCode("AFFECTATION_EXISTS").WithMessage("Affectation déjà existante.");
    }
}








