namespace GymMarket.Application.Models;

public record ExerciseListItem(
    int Id, string Name, string? MainMuscle, string Equipment, ExerciseLevel? Level, string Language, int? ThumbnailId);
