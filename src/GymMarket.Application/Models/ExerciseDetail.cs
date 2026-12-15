namespace GymMarket.Application.Models;

public record ExerciseDetail(
    int Id,
    string Name,
    string? Description,
    string Language,
    LookupItem? MainMuscle,
    IReadOnlyList<LookupItem> SecondaryMuscles,
    LookupItem Equipment,
    ExerciseLevel? Level,
    IReadOnlyList<MediaInfo> Photos,
    MediaInfo? Gif,
    int? ThumbnailId,
    ProvenanceInfo Provenance);
