namespace GymMarket.Application.UseCases.Lookups.Queries.GetMuscles;

public sealed record GetMusclesQuery : IRequest<Result<IReadOnlyList<LookupItem>>>;
