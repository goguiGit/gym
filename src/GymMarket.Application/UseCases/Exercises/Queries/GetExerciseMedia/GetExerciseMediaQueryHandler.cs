namespace GymMarket.Application.UseCases.Exercises.Queries.GetExerciseMedia;

public sealed class GetExerciseMediaQueryHandler(IExerciseRepository exercises)
    : IRequestHandler<GetExerciseMediaQuery, Result<MediaContent>>
{
    public async Task<Result<MediaContent>> Handle(GetExerciseMediaQuery request, CancellationToken cancellationToken)
    {
        var media = await exercises.FindMediaContentAsync(request.MediaId, cancellationToken);
        if (media is null) return Result.NotFound();

        return media;
    }
}
