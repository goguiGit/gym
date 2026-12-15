namespace GymMarket.Application.UseCases.Exercises.Queries.ExerciseMediaExists;

public sealed class ExerciseMediaExistsQueryHandler(IExerciseRepository exercises)
    : IRequestHandler<ExerciseMediaExistsQuery, Result>
{
    public async Task<Result> Handle(ExerciseMediaExistsQuery request, CancellationToken cancellationToken) =>
        await exercises.MediaExistsAsync(request.MediaId, cancellationToken) ? Result.Success() : Result.NotFound();
}
