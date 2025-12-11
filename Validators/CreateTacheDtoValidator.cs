using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Models;
using TecaserTrackr.Api.Controllers;


namespace TecaserTrackr.Api.Validators;

public class CreateTacheDtoValidator : AbstractValidator<CreateTacheDto>
{
    public CreateTacheDtoValidator(ApplicationDbContext context)
    {
        RuleFor(dto => dto.Nom)
            .NotEmpty().WithErrorCode("INVALID_NOM").WithMessage("Nom obligatoire.")
            .MaximumLength(200).WithErrorCode("NOM_TOO_LONG").WithMessage("Nom ne peut pas dépasser 200 caractères.")
            .MustAsync(async (dto, nom, cancellation) =>
                !await context.Taches.AnyAsync(t => t.ProjetId == dto.ProjetId && t.Nom == nom, cancellation))
            .WithErrorCode("TACHE_EXISTS").WithMessage("Nom de tâche déjà existant pour ce projet.");

        RuleFor(dto => dto.ProjetId)
            .NotEmpty().WithErrorCode("INVALID_PROJET_ID").WithMessage("ProjetId est requis.")
            .MustAsync(async (id, cancellation) => await context.Projets.AnyAsync(p => p.Id == id, cancellation))
            .WithErrorCode("PROJET_NOT_FOUND").WithMessage("Projet non trouvé.");
    }
}