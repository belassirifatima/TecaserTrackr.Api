using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using TecaserTrackr.Api.Services;
using TecaserTrackr.Api.Models;

namespace TecaserTrackr.Api.Controllers;

[Route("api/pointage")]
[ApiController]
[Authorize]
public class PointageImportExportController : ControllerBase
{
    private readonly ImportPointageService _importPointageService;
    private readonly ExportPointageService _exportPointageService;
    private readonly ILogger<PointageImportExportController> _logger;

    public PointageImportExportController(
        ImportPointageService importPointageService,
        ExportPointageService exportPointageService,
        ILogger<PointageImportExportController> logger)
    {
        _importPointageService = importPointageService;
        _exportPointageService = exportPointageService;
        _logger = logger;
    }

    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Import([FromForm] ImportPointageRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
        var isAdmin = User.IsInRole("Admin");

        if (request.File == null || request.File.Length == 0)
        {
            _logger.LogWarning("Utilisateur {UserId} a tenté un import avec un fichier manquant ou vide.", userId);
            return BadRequest(new[] { new ErrorResponse { Code = "FILE_REQUIRED", Message = "Fichier d'import requis." } });
        }

        try
        {
            var result = await _importPointageService.ImportPointagesFromExcel(request.File, userId, isAdmin, request.TargetPersonneId);
            _logger.LogInformation("Utilisateur {UserId} a importé {ImportedCount} pointages. Lignes ignorées : {IgnoredCount}, Erreurs : {ErrorCount}.", userId, result.ImportedCount, result.IgnoredCount, result.Errors.Count);
            return Ok(new ImportResultDto
            {
                ImportedCount = result.ImportedCount,
                IgnoredCount = result.IgnoredCount,
                Errors = result.Errors,
                CreatedPointageIds = result.CreatedPointageIds
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Utilisateur {UserId} a rencontré une erreur lors de l'import des pointages.", userId);
            return BadRequest(new[] { new ErrorResponse { Code = "IMPORT_ERROR", Message = "Erreur lors de l'importation des pointages." } });
        }
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export(
        [FromQuery] Guid? personneId,
        [FromQuery] Guid? projetId,
        [FromQuery] string periode,
        [FromQuery] string format,
        [FromQuery] DateTime dateReference,
        [FromQuery] int page = 1,
        [FromQuery] int size = 1000)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
        var isAdmin = User.IsInRole("Admin");

        if (!Enum.TryParse<PeriodeType>(periode, true, out var periodeType))
        {
            _logger.LogWarning("Utilisateur {UserId} a fourni une période invalide : {Periode}.", userId, periode);
            return BadRequest(new[] { new ErrorResponse { Code = "INVALID_PERIODE", Message = "Période invalide. Valeurs attendues : Jour, Semaine, Mois, An." } });
        }

        if (!new[] { "excel", "pdf" }.Contains(format.ToLower()))
        {
            _logger.LogWarning("Utilisateur {UserId} a fourni un format d'export invalide : {Format}.", userId, format);
            return BadRequest(new[] { new ErrorResponse { Code = "INVALID_FORMAT", Message = "Format doit être 'excel' ou 'pdf'." } });
        }

        try
        {
            byte[] bytes = format.ToLower() switch
            {
                "excel" => await _exportPointageService.ExportToExcel(personneId ?? userId, projetId, periodeType, dateReference, isAdmin, page, size),
                "pdf" => await _exportPointageService.ExportToPdf(personneId ?? userId, projetId, periodeType, dateReference, isAdmin, size),
                _ => throw new ArgumentException("Format invalide.")
            };

            if (bytes == null || bytes.Length == 0)
            {
                _logger.LogWarning("Utilisateur {UserId} a tenté d'exporter ({Format}) sans pointages correspondants.", userId, format);
                return NotFound(new[] { new ErrorResponse { Code = "NO_DATA", Message = "Aucun pointage à exporter." } });
            }

            var contentType = format.ToLower() == "excel" ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" : "application/pdf";
            var fileName = $"pointages.{format.ToLower()}";

            _logger.LogInformation("Utilisateur {UserId} a exporté {Format} avec {ByteCount} octets.", userId, format, bytes.Length);
            return File(bytes, contentType, fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Utilisateur {UserId} a rencontré une erreur lors de l'export des pointages ({Format}).", userId, format);
            return StatusCode(500, new[] { new ErrorResponse { Code = "INTERNAL_SERVER_ERROR", Message = "Erreur lors de l'exportation des pointages." } });
        }
    }
}
