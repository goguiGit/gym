namespace GymMarket.Application.Interfaces.Repositories;

public interface IMuscleRepository
{
    Task<IReadOnlyList<LookupItem>> GetAllAsync(CancellationToken cancellationToken);

    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);

    Task<int> CountAsync(IReadOnlyList<int> ids, CancellationToken cancellationToken);

    Task<Dictionary<int, int>> GetIdsByWgerIdAsync(CancellationToken cancellationToken);
}
