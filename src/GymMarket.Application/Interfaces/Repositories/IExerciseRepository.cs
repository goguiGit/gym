namespace GymMarket.Application.Interfaces.Repositories;

public interface IExerciseRepository
{
    Task<PagedList<ExerciseListItem>> SearchAsync(
        string? name, int? muscleId, int? equipmentId, int page, int pageSize, CancellationToken cancellationToken);

    Task<ExerciseDetail?> FindDetailAsync(int id, CancellationToken cancellationToken);

    Task<MediaContent?> FindMediaContentAsync(int mediaId, CancellationToken cancellationToken);

    Task<bool> MediaExistsAsync(int mediaId, CancellationToken cancellationToken);
}
