namespace GymMarket.Application.UseCases.Exercises.Queries.ExerciseMediaExists;

// Answers a cache revalidation without reading the image bytes.
public sealed record ExerciseMediaExistsQuery(int MediaId) : IRequest<Result>;
