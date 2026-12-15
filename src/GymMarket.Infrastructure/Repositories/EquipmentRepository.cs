using GymMarket.Application.Interfaces.Repositories;
using GymMarket.Application.Models;
using Microsoft.EntityFrameworkCore;

namespace GymMarket.Infrastructure.Repositories;

public sealed class EquipmentRepository(GymMarketDbContext db) : IEquipmentRepository
{
    public async Task<IReadOnlyList<LookupItem>> GetAllAsync(CancellationToken cancellationToken) =>
        await db.Equipment.OrderBy(e => e.Name).Select(e => new LookupItem(e.Id, e.Name)).ToListAsync(cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken) =>
        db.Equipment.AnyAsync(e => e.Id == id, cancellationToken);
}
