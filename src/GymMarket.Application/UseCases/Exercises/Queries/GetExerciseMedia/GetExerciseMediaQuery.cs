namespace GymMarket.Application.UseCases.Exercises.Queries.GetExerciseMedia;

public sealed record GetExerciseMediaQuery(int MediaId) : IRequest<Result<MediaContent>>;
