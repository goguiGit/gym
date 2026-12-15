namespace GymMarket.Application.Interfaces.Repositories;

public interface IMuscleRepository
{
    Task<IReadOnlyList<LookupItem>> GetAllAsync(CancellationToken cancellationToken);
}
