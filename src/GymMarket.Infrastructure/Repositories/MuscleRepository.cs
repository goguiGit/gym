using GymMarket.Application.Interfaces.Repositories;
using GymMarket.Application.Models;
using Microsoft.EntityFrameworkCore;

namespace GymMarket.Infrastructure.Repositories;

public sealed class MuscleRepository(GymMarketDbContext db) : IMuscleRepository
{
    public async Task<IReadOnlyList<LookupItem>> GetAllAsync(CancellationToken cancellationToken) =>
        await db.Muscles.OrderBy(m => m.Name).Select(m => new LookupItem(m.Id, m.Name)).ToListAsync(cancellationToken);
}
