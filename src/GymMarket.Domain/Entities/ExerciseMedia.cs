using GymMarket.Domain.Enums;

namespace GymMarket.Domain.Entities;

public class ExerciseMedia
{
    public int Id { get; set; }
    public int ExerciseId { get; set; }
    public MediaKind Kind { get; set; }
    public required string ContentType { get; set; }
    public required byte[] Content { get; set; }
    public int SizeBytes { get; set; }
    public int SortOrder { get; set; }
    public string? SourceUrl { get; set; }
    public string? License { get; set; }
    public string? LicenseAuthor { get; set; }
}
