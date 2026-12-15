namespace GymMarket.Application.UseCases.Exercises.Queries.GetExercise;

public sealed class GetExerciseQueryHandler(IExerciseRepository exercises)
    : IRequestHandler<GetExerciseQuery, Result<ExerciseDetail>>
{
    public async Task<Result<ExerciseDetail>> Handle(GetExerciseQuery request, CancellationToken cancellationToken)
    {
        var detail = await exercises.FindDetailAsync(request.Id, cancellationToken);
        if (detail is null) return Result.NotFound();

        return detail;
    }
}
