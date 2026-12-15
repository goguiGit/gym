namespace GymMarket.Application.UseCases.Exercises.Queries.SearchExercises;

public sealed record SearchExercisesQuery(string? Name, int? MuscleId, int? EquipmentId, int Page)
    : IRequest<Result<PagedList<ExerciseListItem>>>;
