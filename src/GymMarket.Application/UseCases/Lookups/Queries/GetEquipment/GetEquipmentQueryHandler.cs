namespace GymMarket.Application.UseCases.Lookups.Queries.GetEquipment;

public sealed class GetEquipmentQueryHandler(IEquipmentRepository equipment)
    : IRequestHandler<GetEquipmentQuery, Result<IReadOnlyList<LookupItem>>>
{
    public async Task<Result<IReadOnlyList<LookupItem>>> Handle(GetEquipmentQuery request, CancellationToken cancellationToken) =>
        Result.Success(await equipment.GetAllAsync(cancellationToken));
}
