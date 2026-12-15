namespace GymMarket.Application.UseCases.Lookups.Queries.GetEquipment;

public sealed record GetEquipmentQuery : IRequest<Result<IReadOnlyList<LookupItem>>>;
