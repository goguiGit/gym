namespace GymMarket.Application.Interfaces.Repositories;

public interface IExerciseRepository
{
    Task<PagedList<ExerciseListItem>> SearchAsync(
        string? name, int? muscleId, int? equipmentId, int page, int pageSize, CancellationToken cancellationToken);

    Task<ExerciseDetail?> FindDetailAsync(int id, CancellationToken cancellationToken);

    // Tracked, with its secondary muscles and media, ready to be changed and saved.
    Task<Exercise?> FindWithMediaAsync(int id, CancellationToken cancellationToken);

    void Add(Exercise exercise);

    // Deletes at once, outside the unit of work.
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);

    Task<HashSet<int>> GetSourceIdsAsync(ExerciseSource source, CancellationToken cancellationToken);

    // Saves the exercise on its own and stops tracking it: a long import keeps what it
    // already saved when a later item fails, and does not hold every photo in memory.
    Task SaveImportedAsync(Exercise exercise, CancellationToken cancellationToken);

    Task<MediaContent?> FindMediaContentAsync(int mediaId, CancellationToken cancellationToken);

    Task<bool> MediaExistsAsync(int mediaId, CancellationToken cancellationToken);
}
