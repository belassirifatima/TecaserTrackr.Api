namespace TecaserTrackr.Api.Models.Dto;

public class ImportResultDto
{
    public int ImportedCount { get; set; }
    public int IgnoredCount { get; set; }
    public List<string> Errors { get; set; } = new List<string>();
    public List<Guid> CreatedPointageIds { get; set; } = new List<Guid>();
}