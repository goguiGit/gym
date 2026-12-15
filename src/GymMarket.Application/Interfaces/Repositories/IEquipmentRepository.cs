namespace GymMarket.Application.Interfaces.Repositories;

public interface IEquipmentRepository
{
    Task<IReadOnlyList<LookupItem>> GetAllAsync(CancellationToken cancellationToken);

    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);

    Task<Dictionary<int, int>> GetIdsByWgerIdAsync(CancellationToken cancellationToken);
}
