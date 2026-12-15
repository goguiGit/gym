using GymMarket.Application.Interfaces;

namespace GymMarket.Infrastructure.Repositories;

public sealed class UnitOfWork(GymMarketDbContext db) : IUnitOfWork
{
    public Task SaveEntitiesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
