using System.Runtime.CompilerServices;
using System.Text.Json;

namespace GymMarket.Api.Import.Wger;

public sealed class WgerClient(HttpClient http)
{
    public const string BaseUrl = "https://wger.de/api/v2/";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public async IAsyncEnumerable<WgerExercise> GetExercisesAsync([EnumeratorCancellation] CancellationToken ct)
    {
        string? url = "exerciseinfo/?limit=100";
        while (url is not null)
        {
            var page = await http.GetFromJsonAsync<WgerPage<WgerExercise>>(url, Json, ct)
                ?? throw new HttpRequestException("wger returned an empty page.");
            foreach (var exercise in page.Results) yield return exercise;
            url = page.Next is null ? null : EnsureWger(page.Next);
        }
    }

    public async Task<IReadOnlyDictionary<int, WgerLicense>> GetLicensesAsync(CancellationToken ct)
    {
        var page = await http.GetFromJsonAsync<WgerPage<WgerLicense>>("license/?limit=100", Json, ct)
            ?? throw new HttpRequestException("wger returned an empty license list.");
        return page.Results.ToDictionary(l => l.Id);
    }

    public Task<byte[]> DownloadAsync(string url, CancellationToken ct) => http.GetByteArrayAsync(EnsureWger(url), ct);

    // URLs inside wger's answers are data: never follow one to another host.
    private static string EnsureWger(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || uri.Host != "wger.de")
            throw new HttpRequestException($"Refusing a URL outside https://wger.de: {url}");
        return url;
    }
}
