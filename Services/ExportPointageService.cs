using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace TecaserTrackr.Api.Services;

public class ExportPointageService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ExportPointageService> _logger;

    public ExportPointageService(ApplicationDbContext context, ILogger<ExportPointageService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<byte[]> ExportToExcel(Guid personneId, Guid? projetId, PeriodeType periode, DateTime dateReference, bool isAdmin, int page, int size)
    {
        var query = await BuildExportQuery(personneId, projetId, periode, dateReference, isAdmin);
        var pointages = await query.Skip((page - 1) * size).Take(size).ToListAsync();

        if (!pointages.Any())
        {
            _logger.LogWarning("Aucun pointage trouvé pour l'export Excel (PersonneId: {PersonneId}, ProjetId: {ProjetId}, Période: {Periode}).", personneId, projetId, periode);
            return Array.Empty<byte>();
        }

        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        using var package = new ExcelPackage();
        var worksheet = package.Workbook.Worksheets.Add("Pointages");

        worksheet.Cells[1, 1].Value = "ID";
        worksheet.Cells[1, 2].Value = "Personne ID";
        worksheet.Cells[1, 3].Value = "Projet ID";
        worksheet.Cells[1, 4].Value = "Tâche ID";
        worksheet.Cells[1, 5].Value = "Date";
        worksheet.Cells[1, 6].Value = "Heure Début";
        worksheet.Cells[1, 7].Value = "Heure Fin";
        worksheet.Cells[1, 8].Value = "Durée (h)";
        worksheet.Cells[1, 9].Value = "Montant";
        worksheet.Cells[1, 10].Value = "Description";
        worksheet.Cells[1, 11].Value = "Mois";
        worksheet.Cells[1, 12].Value = "Date Création";
        worksheet.Cells[1, 13].Value = "Source";

        for (int i = 0; i < pointages.Count; i++)
        {
            var pointage = pointages[i];
            worksheet.Cells[i + 2, 1].Value = pointage.Id.ToString();
            worksheet.Cells[i + 2, 2].Value = pointage.PersonneId.ToString();
            worksheet.Cells[i + 2, 3].Value = pointage.ProjetId.ToString();
            worksheet.Cells[i + 2, 4].Value = pointage.TacheId.ToString();
            worksheet.Cells[i + 2, 5].Value = pointage.Date.ToString("yyyy-MM-dd");
            worksheet.Cells[i + 2, 6].Value = pointage.HeureDebut.ToString("HH:mm");
            worksheet.Cells[i + 2, 7].Value = pointage.HeureFin.ToString("HH:mm");
            worksheet.Cells[i + 2, 8].Value = pointage.Duree;
            worksheet.Cells[i + 2, 9].Value = pointage.MontantPersonne;
            worksheet.Cells[i + 2, 10].Value = pointage.Description;
            worksheet.Cells[i + 2, 11].Value = pointage.Mois;
            worksheet.Cells[i + 2, 12].Value = pointage.DateCreation.ToString("yyyy-MM-dd HH:mm:ss");
            worksheet.Cells[i + 2, 13].Value = pointage.Source;
        }

        worksheet.Cells.AutoFitColumns();
        var bytes = package.GetAsByteArray();
        _logger.LogInformation("Export Excel généré avec {Count} pointages pour PersonneId: {PersonneId}, Période: {Periode}.", pointages.Count, personneId, periode);
        return bytes;
    }

    public async Task<byte[]> ExportToPdf(Guid personneId, Guid? projetId, PeriodeType periode, DateTime dateReference, bool isAdmin, int chunkSize = 1000)
{
    var query = await BuildExportQuery(personneId, projetId, periode, dateReference, isAdmin);
    var pointages = await query.Take(chunkSize).ToListAsync();

    if (!pointages.Any())
    {
        _logger.LogWarning("Aucun pointage trouvé pour l'export PDF (PersonneId: {PersonneId}, ProjetId: {ProjetId}, Période: {Periode}).", personneId, projetId, periode);
        return Array.Empty<byte>();
    }

    var document = Document.Create(container =>
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(x => x.FontSize(10));

            page.Header()
                .Text("Liste des Pointages")
                .FontSize(20)
                .Bold()
                .FontColor(Colors.Blue.Darken2)
                .AlignCenter();

            page.Header()
                .Text($"Période: {periode} | Date: {dateReference:yyyy-MM-dd}")
                .FontSize(12)
                .SemiBold()
                .AlignCenter();

            page.Content()
                .PaddingVertical(20)
                .Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(); // ID
                        columns.RelativeColumn(); // Personne
                        columns.RelativeColumn(); // Projet
                        columns.RelativeColumn(); // Tâche
                        columns.ConstantColumn(80); // Date
                        columns.ConstantColumn(70); // Début
                        columns.ConstantColumn(70); // Fin
                        columns.ConstantColumn(60); // Durée
                        columns.ConstantColumn(70); // Montant
                    });

                    // En-tête
                    table.Header(header =>
                    {
                        header.Cell().Element(CellStyle).Text("ID").Bold();
                        header.Cell().Element(CellStyle).Text("Personne").Bold();
                        header.Cell().Element(CellStyle).Text("Projet").Bold();
                        header.Cell().Element(CellStyle).Text("Tâche").Bold();
                        header.Cell().Element(CellStyle).Text("Date").Bold();
                        header.Cell().Element(CellStyle).Text("Début").Bold();
                        header.Cell().Element(CellStyle).Text("Fin").Bold();
                        header.Cell().Element(CellStyle).Text("Durée").Bold();
                        header.Cell().Element(CellStyle).Text("Montant").Bold();

                        static IContainer CellStyle(IContainer cell)
                            => cell.Background(Colors.Grey.Lighten2).Padding(5);
                    });

                    // Données
                    foreach (var p in pointages)
                    {
                        table.Cell().Element(CellStyle).Text(p.Id.ToString().Substring(0, 8));
                        table.Cell().Element(CellStyle).Text(p.Personne?.Nom ?? "Inconnu");
                        table.Cell().Element(CellStyle).Text(p.Projet?.Nom ?? "Sans projet");
                        table.Cell().Element(CellStyle).Text(p.Tache?.Nom ?? "-");
                        table.Cell().Element(CellStyle).Text(p.Date.ToString("yyyy-MM-dd"));
                        table.Cell().Element(CellStyle).Text(p.HeureDebut.ToString(@"hh\:mm"));
                        table.Cell().Element(CellStyle).Text(p.HeureFin.ToString(@"hh\:mm"));
                        table.Cell().Element(CellStyle).Text($"{p.Duree:F2}h");
                        table.Cell().Element(CellStyle).Text($"{p.MontantPersonne:F2} DH");

                        static IContainer CellStyle(IContainer cell)
                            => cell.Padding(5).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
                    }
                });

            page.Footer()
                .AlignCenter()
                .Text(text =>
                {
                    text.Span("Page ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                    text.Span(" | Généré le ");
                    text.Span(DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                });
        });
    });

    var bytes = document.GeneratePdf();
    _logger.LogInformation("Export PDF QuestPDF généré avec {Count} pointages.", pointages.Count);
    return bytes;
}
    private async Task<IQueryable<Pointage>> BuildExportQuery(Guid personneId, Guid? projetId, PeriodeType periode, DateTime dateReference, bool isAdmin)
    {
        var query = _context.Pointages.AsNoTracking().Where(p => p.PersonneId == personneId);
        if (!isAdmin)
            query = query.Where(p => p.PersonneId == personneId);

        if (projetId.HasValue)
            query = query.Where(p => p.ProjetId == projetId.Value);

        var dateOnlyRef = DateOnly.FromDateTime(dateReference);
        query = periode switch
        {
            PeriodeType.Jour => query.Where(p => p.Date == dateOnlyRef),
            PeriodeType.Semaine => query.Where(p => p.Date >= DateOnly.FromDateTime(dateReference.AddDays(-(int)dateReference.DayOfWeek)) &&
                                                  p.Date <= DateOnly.FromDateTime(dateReference.AddDays(6 - (int)dateReference.DayOfWeek))),
            PeriodeType.Mois => query.Where(p => p.Date.Month == dateReference.Month && p.Date.Year == dateReference.Year),
            PeriodeType.An => query.Where(p => p.Date.Year == dateReference.Year),
            _ => throw new ArgumentException("Période invalide.")
        };

        return query.OrderBy(p => p.Date).ThenBy(p => p.HeureDebut);
    }
}

/*public enum PeriodeType
{
    Jour,
    Semaine,
    Mois,
    An
}*/