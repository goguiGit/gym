using GymMarket.Application.Interfaces.Repositories;
using GymMarket.Application.Models;
using Microsoft.EntityFrameworkCore;

namespace GymMarket.Infrastructure.Repositories;

public sealed class MuscleRepository(GymMarketDbContext db) : IMuscleRepository
{
    public async Task<IReadOnlyList<LookupItem>> GetAllAsync(CancellationToken cancellationToken) =>
        await db.Muscles.OrderBy(m => m.Name).Select(m => new LookupItem(m.Id, m.Name)).ToListAsync(cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken) =>
        db.Muscles.AnyAsync(m => m.Id == id, cancellationToken);

    public Task<int> CountAsync(IReadOnlyList<int> ids, CancellationToken cancellationToken) =>
        db.Muscles.CountAsync(m => ids.Contains(m.Id), cancellationToken);

    public Task<Dictionary<int, int>> GetIdsByWgerIdAsync(CancellationToken cancellationToken) =>
        db.Muscles.Where(m => m.WgerId != null).ToDictionaryAsync(m => m.WgerId!.Value, m => m.Id, cancellationToken);
}
