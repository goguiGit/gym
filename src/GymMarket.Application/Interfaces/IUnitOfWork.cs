namespace GymMarket.Application.Interfaces;

public interface IUnitOfWork
{
    Task SaveEntitiesAsync(CancellationToken cancellationToken);
}
