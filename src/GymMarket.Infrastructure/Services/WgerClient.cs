using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using GymMarket.Application.Interfaces;
using GymMarket.Application.UseCases.Exercises.Commands.ImportWgerExercises.Models;

namespace GymMarket.Infrastructure.Services;

public sealed class WgerClient(HttpClient http) : IWgerClient
{
    public const string BaseUrl = "https://wger.de/api/v2/";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public async IAsyncEnumerable<WgerExercise> GetExercisesAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string? url = "exerciseinfo/?limit=100";
        while (url is not null)
        {
            var page = await http.GetFromJsonAsync<WgerPage<WgerExercise>>(url, Json, cancellationToken)
                ?? throw new HttpRequestException("wger returned an empty page.");
            foreach (var exercise in page.Results) yield return exercise;
            url = page.Next is null ? null : EnsureWger(page.Next);
        }
    }

    public async Task<IReadOnlyDictionary<int, WgerLicense>> GetLicensesAsync(CancellationToken cancellationToken)
    {
        var page = await http.GetFromJsonAsync<WgerPage<WgerLicense>>("license/?limit=100", Json, cancellationToken)
            ?? throw new HttpRequestException("wger returned an empty license list.");
        return page.Results.ToDictionary(l => l.Id);
    }

    public Task<byte[]> DownloadAsync(string url, CancellationToken cancellationToken) =>
        http.GetByteArrayAsync(EnsureWger(url), cancellationToken);

    // URLs inside wger's answers are data: never follow one to another host.
    private static string EnsureWger(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || uri.Host != "wger.de")
            throw new HttpRequestException($"Refusing a URL outside https://wger.de: {url}");
        return url;
    }
}

internal sealed record WgerPage<T>(string? Next, IReadOnlyList<T> Results);
