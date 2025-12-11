using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Interfaces;
using TecaserTrackr.Api.Models;

namespace TecaserTrackr.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public DashboardController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet("projets")]
    public async Task<IActionResult> GetDashboardProjets([FromQuery] string periode = "mensuel", [FromQuery] DateTime? dateDebut = null)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
        var isAdmin = User.IsInRole("Admin");

        var projetsQuery = isAdmin
            ? _unitOfWork.GetDbContext().Projets.AsNoTracking()
            : _unitOfWork.GetDbContext().Affectations.AsNoTracking()
                .Where(a => a.PersonneId == userId)
                .Select(a => a.Projet);

        var projets = await projetsQuery
            .Select(p => new { p.Id, p.Nom, p.CodeProjet, p.HeuresPrevues, p.TauxHoraireProjet, p.DateDebut, p.DateFin })
            .ToListAsync();

        var pointagesQuery = isAdmin
            ? _unitOfWork.GetDbContext().Pointages.AsNoTracking()
            : _unitOfWork.GetDbContext().Pointages.AsNoTracking()
                .Where(p => p.PersonneId == userId);

        if (dateDebut.HasValue)
            pointagesQuery = ApplyPeriodeFilter(pointagesQuery, periode, dateDebut.Value);

        var pointagesGroupes = await pointagesQuery
            .GroupBy(p => p.ProjetId)
            .Select(g => new
            {
                ProjetId = g.Key,
                HeuresReelles = g.Sum(p => p.Duree),
                CoutReel = g.Sum(p => p.MontantPersonne),
                Pointages = g.Select(p => new PointageDashboardDto
                {
                    PersonneId = p.PersonneId,
                    NomPersonne = p.Personne.Nom,
                    Date = p.Date,
                    Duree = p.Duree,
                    MontantPersonne = p.MontantPersonne
                }).ToList()
            })
            .ToDictionaryAsync(g => g.ProjetId);

        var result = projets.Select(pr =>
        {
            pointagesGroupes.TryGetValue(pr.Id, out var groupe);
            var heuresReelles = groupe?.HeuresReelles ?? 0;
            var coutReel = groupe?.CoutReel ?? 0;
            var pointages = groupe?.Pointages ?? new List<PointageDashboardDto>();
            double avancementAttendu = CalculateAvancementAttendu(pr.DateDebut, pr.DateFin);
            double avancementReel = pr.HeuresPrevues > 0 ? (double)(heuresReelles / pr.HeuresPrevues) * 100 : 0;
            avancementReel = Math.Min(Math.Max(avancementReel, 0), 100);
            avancementAttendu = Math.Min(Math.Max(avancementAttendu, 0), 100);

            return new DashboardProjetDto
            {
                Id = pr.Id,
                Nom = pr.Nom,
                CodeProjet = pr.CodeProjet,
                HeuresPrevues = pr.HeuresPrevues,
                HeuresReelles = heuresReelles,
                CoutPrevu = pr.HeuresPrevues * pr.TauxHoraireProjet,
                CoutReel = coutReel,
                AvancementAttendu = Math.Round(avancementAttendu, 2),
                AvancementReel = Math.Round(avancementReel, 2),
                Pointages = pointages
            };
        }).ToList();

        return Ok(result);
    }

    [HttpGet("pourcentage-employes")]
    public async Task<IActionResult> GetPourcentageTravail([FromQuery] Guid projetId)
    {
        var pointagesWithPersonnes = await _unitOfWork.GetDbContext().Pointages.AsNoTracking()
            .Where(p => p.ProjetId == projetId)
            .GroupBy(p => p.PersonneId)
            .Select(g => new
            {
                PersonneId = g.Key,
                Nom = g.First().Personne.Nom,
                Heures = g.Sum(p => p.Duree)
            })
            .ToListAsync();

        var totalHeures = pointagesWithPersonnes.Sum(p => p.Heures);
        if (totalHeures == 0) totalHeures = 1;

        var result = pointagesWithPersonnes.Select(p => new PourcentageTravailDto
        {
            Id = p.PersonneId,
            Nom = p.Nom,
            Heures = p.Heures,
            Pourcentage = Math.Round((double)(p.Heures / totalHeures) * 100, 2)
        })
        .OrderByDescending(x => x.Pourcentage)
        .ToList();

        if (result.Any())
            result[0].IsMax = true;

        return Ok(result);
    }

    [HttpGet("courbe-cout")]
    public async Task<IActionResult> GetCourbeCout([FromQuery] Guid projetId)
    {
        var pointages = await _unitOfWork.GetDbContext().Pointages.AsNoTracking()
            .Where(p => p.ProjetId == projetId)
            .OrderBy(p => p.Date)
            .Select(p => new { p.Date, p.MontantPersonne })
            .ToListAsync();

        var cumul = 0m;
        var data = pointages.Select(p =>
        {
            cumul += p.MontantPersonne;
            return new CourbeCoutDto { Date = p.Date, MontantCumul = cumul };
        }).ToList();

        return Ok(data);
    }

    private double CalculateAvancementAttendu(DateOnly debut, DateOnly fin)
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        if (fin <= debut) return 100;
        if (now < debut) return 0;
        if (now > fin) return 100;
        int totalDays = fin.DayNumber - debut.DayNumber;
        int elapsedDays = now.DayNumber - debut.DayNumber;
        return totalDays > 0 ? ((double)elapsedDays / totalDays) * 100 : 100;
    }

    private IQueryable<Pointage> ApplyPeriodeFilter(IQueryable<Pointage> query, string periode, DateTime dateDebut)
    {
        var dateOnlyRef = DateOnly.FromDateTime(dateDebut);
        return periode.ToLower() switch
        {
            "quotidien" => query.Where(p => p.Date == dateOnlyRef),
            "hebdo" => query.Where(p => p.Date >= DateOnly.FromDateTime(dateDebut.AddDays(-(int)dateDebut.DayOfWeek)) && p.Date <= DateOnly.FromDateTime(dateDebut.AddDays(6 - (int)dateDebut.DayOfWeek))),
            "mensuel" => query.Where(p => p.Date.Month == dateDebut.Month && p.Date.Year == dateDebut.Year),
            "annuel" => query.Where(p => p.Date.Year == dateDebut.Year),
            _ => throw new ArgumentException("Période invalide.")
        };
    }
}

public class DashboardProjetDto
{
    public Guid Id { get; set; }
    public required string Nom { get; set; }
    public required string CodeProjet { get; set; }
    public decimal HeuresPrevues { get; set; }
    public decimal HeuresReelles { get; set; }
    public decimal CoutPrevu { get; set; }
    public decimal CoutReel { get; set; }
    public double AvancementAttendu { get; set; }
    public double AvancementReel { get; set; }
    public List<PointageDashboardDto> Pointages { get; set; }
}

public class PointageDashboardDto
{
    public Guid PersonneId { get; set; }
    public string NomPersonne { get; set; }
    public DateOnly Date { get; set; }
    public decimal Duree { get; set; }
    public decimal MontantPersonne { get; set; }
}

public class PourcentageTravailDto
{
    public Guid Id { get; set; }
    public string Nom { get; set; }
    public decimal Heures { get; set; }
    public double Pourcentage { get; set; }
    public bool IsMax { get; set; }
}

public class CourbeCoutDto
{
    public DateOnly Date { get; set; }
    public decimal MontantCumul { get; set; }
}