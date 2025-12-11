using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Interfaces;
using TecaserTrackr.Api.Models;

namespace TecaserTrackr.Api.Services;

public class ImportPointageService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPointageService _pointageService;
    private readonly ILogger<ImportPointageService> _logger;

    public ImportPointageService(IUnitOfWork unitOfWork, IPointageService pointageService, ILogger<ImportPointageService> logger)
    {
        _unitOfWork = unitOfWork;
        _pointageService = pointageService;
        _logger = logger;
    }

    public async Task<ImportResultDto> ImportPointagesFromExcel(IFormFile file, Guid userId, bool isAdmin, Guid? targetPersonneId)
    {
        var result = new ImportResultDto();
        var pointages = new List<Pointage>();
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            using var package = new ExcelPackage(stream);
            var worksheet = package.Workbook.Worksheets[0];

            const int batchSize = 100;
            for (int row = 2; row <= worksheet.Dimension.Rows; row++)
            {
                try
                {
                    var personneId = isAdmin && targetPersonneId.HasValue ? targetPersonneId.Value : userId;
                    var projetId = Guid.TryParse(worksheet.Cells[row, 1].Text, out var pid) ? pid : Guid.Empty;
                    var tacheId = Guid.TryParse(worksheet.Cells[row, 2].Text, out var tid) ? tid : Guid.Empty;
                    var date = DateOnly.TryParse(worksheet.Cells[row, 3].Text, out var d) ? d : DateOnly.MinValue;
                    var heureDebut = TimeOnly.TryParse(worksheet.Cells[row, 4].Text, out var hd) ? hd : TimeOnly.MinValue;
                    var heureFin = TimeOnly.TryParse(worksheet.Cells[row, 5].Text, out var hf) ? hf : TimeOnly.MinValue;
                    var description = worksheet.Cells[row, 6].Text;

                    var pointage = new Pointage
                    {
                        Id = Guid.NewGuid(),
                        PersonneId = personneId,
                        ProjetId = projetId,
                        TacheId = tacheId,
                        Date = date,
                        HeureDebut = heureDebut,
                        HeureFin = heureFin,
                        Description = string.IsNullOrWhiteSpace(description) ? null : description,
                        Source = "Import"
                    };

                    var calculResult = await _pointageService.CalculerEtCompleterPointageAsync(pointage);
                    if (!calculResult.IsValid)
                    {
                        result.Errors.AddRange(calculResult.Errors.Select(e => $"Ligne {row}: {e}"));
                        result.IgnoredCount++;
                        continue;
                    }

                    var validation = await _pointageService.ValiderPointageAsync(pointage);
                    if (!validation.IsValid)
                    {
                        result.Errors.AddRange(validation.Errors.Select(e => $"Ligne {row}: {e}"));
                        result.IgnoredCount++;
                        continue;
                    }

                    pointages.Add(pointage);
                    result.CreatedPointageIds.Add(pointage.Id);
                    result.ImportedCount++;

                    if (pointages.Count % batchSize == 0)
                    {
                        _unitOfWork.GetDbContext().Pointages.AddRange(pointages);
                        await _unitOfWork.SaveChangesAsync();
                        _unitOfWork.GetDbContext().ChangeTracker.Clear();
                        pointages.Clear();
                    }
                }
                catch (Exception ex)
                {
                    result.Errors.Add($"Ligne {row}: Erreur de formatage des données.");
                    result.IgnoredCount++;
                    _logger.LogWarning(ex, "Erreur lors du traitement de la ligne {Row} par l'utilisateur {UserId}.", row, userId);
                }
            }

            if (pointages.Any())
            {
                _unitOfWork.GetDbContext().Pointages.AddRange(pointages);
                await _unitOfWork.SaveChangesAsync();
                _unitOfWork.GetDbContext().ChangeTracker.Clear();
            }

            _unitOfWork.GetDbContext().AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Action = "ImportPointages",
                Timestamp = DateTime.UtcNow,
                Details = $"Import de {result.ImportedCount} pointages par utilisateur {userId}"
            });

            await _unitOfWork.CommitTransactionAsync();
            _logger.LogInformation("Utilisateur {UserId} a importé {ImportedCount} pointages. Lignes ignorées : {IgnoredCount}, Erreurs : {ErrorCount}.",
                userId, result.ImportedCount, result.IgnoredCount, result.Errors.Count);

            return result;
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Utilisateur {UserId} a rencontré une erreur lors de l'importation des pointages.", userId);
            return result;
        }
    }
}

public class ImportResultDto
{
    public int ImportedCount { get; set; }
    public int IgnoredCount { get; set; }
    public List<string> Errors { get; set; } = new List<string>();
    public List<Guid> CreatedPointageIds { get; set; } = new List<Guid>();
}