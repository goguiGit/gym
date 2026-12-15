namespace GymMarket.Application.UseCases.Exercises.Commands;

// Fields shared by create and update, as the form sent them: a number that could not be parsed arrives as null.
public abstract record ExerciseCommand : IRequest<Result<ExerciseDetail>>
{
    public string? Name { get; init; }
    public string? Description { get; init; }
    public string? Language { get; init; }
    public int? MainMuscleId { get; init; }
    public IReadOnlyList<int?> SecondaryMuscleIds { get; init; } = [];
    public int? EquipmentId { get; init; }
    public string? Level { get; init; }
    public IReadOnlyList<UploadedImage> Photos { get; init; } = [];
    public UploadedImage? Gif { get; init; }

    public IReadOnlyList<int> SecondaryMuscleIdsWithoutMain() =>
        SecondaryMuscleIds.OfType<int>().Distinct().Where(id => id != MainMuscleId).ToList();

    // False when Level has text that is not a level; an empty Level is valid and means none.
    public bool TryGetLevel(out ExerciseLevel? level)
    {
        level = null;
        if (string.IsNullOrEmpty(Level)) return true;
        if (!Enum.TryParse<ExerciseLevel>(Level, out var parsed) || !Enum.IsDefined(parsed)) return false;

        level = parsed;
        return true;
    }
}
