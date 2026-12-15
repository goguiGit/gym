namespace GymMarket.Application.UseCases.Lookups.Queries.GetMuscles;

public sealed class GetMusclesQueryHandler(IMuscleRepository muscles)
    : IRequestHandler<GetMusclesQuery, Result<IReadOnlyList<LookupItem>>>
{
    public async Task<Result<IReadOnlyList<LookupItem>>> Handle(GetMusclesQuery request, CancellationToken cancellationToken) =>
        Result.Success(await muscles.GetAllAsync(cancellationToken));
}
