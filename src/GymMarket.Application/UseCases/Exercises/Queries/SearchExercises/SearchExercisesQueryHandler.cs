namespace GymMarket.Application.UseCases.Exercises.Queries.SearchExercises;

public sealed class SearchExercisesQueryHandler(IExerciseRepository exercises)
    : IRequestHandler<SearchExercisesQuery, Result<PagedList<ExerciseListItem>>>
{
    public const int PageSize = 20;

    public async Task<Result<PagedList<ExerciseListItem>>> Handle(SearchExercisesQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Clamp(request.Page, 1, int.MaxValue / PageSize);
        return await exercises.SearchAsync(request.Name, request.MuscleId, request.EquipmentId, page, PageSize, cancellationToken);
    }
}
