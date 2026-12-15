using GymMarket.Application.UseCases.Exercises.Commands.ImportWgerExercises.Models;

namespace GymMarket.Application.Interfaces;

public interface IWgerClient
{
    IAsyncEnumerable<WgerExercise> GetExercisesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<int, WgerLicense>> GetLicensesAsync(CancellationToken cancellationToken);

    Task<byte[]> DownloadAsync(string url, CancellationToken cancellationToken);
}
