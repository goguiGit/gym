using GymMarket.Api.Data;
using GymMarket.Api.Features.Lookups;

namespace GymMarket.Api.Features.Exercises;

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public record ExerciseListItem(
    int Id, string Name, string? MainMuscle, string Equipment, ExerciseLevel? Level, string Language, int? ThumbnailId);

public record MediaInfo(int Id, string? License, string? LicenseAuthor, string? SourceUrl);

public record ProvenanceInfo(ExerciseSource Source, string? SourceUrl, string? License, string? LicenseAuthor);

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
