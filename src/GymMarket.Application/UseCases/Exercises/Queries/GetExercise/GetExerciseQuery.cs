namespace GymMarket.Application.UseCases.Exercises.Queries.GetExercise;

public sealed record GetExerciseQuery(int Id) : IRequest<Result<ExerciseDetail>>;
