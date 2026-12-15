namespace GymMarket.Application.Interfaces.Repositories;

public interface IEquipmentRepository
{
    Task<IReadOnlyList<LookupItem>> GetAllAsync(CancellationToken cancellationToken);
}
