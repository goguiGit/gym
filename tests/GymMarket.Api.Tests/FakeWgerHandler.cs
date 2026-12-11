using System.Net;
using System.Text;

namespace GymMarket.Api.Tests;

// Serves the canned wger responses in Fixtures/; any other URL answers 404.
public sealed class FakeWgerHandler : HttpMessageHandler
{
    private static readonly Dictionary<string, string> Pages = new()
    {
        ["https://wger.de/api/v2/exerciseinfo/?limit=100"] = "wger-exerciseinfo-1.json",
        ["https://wger.de/api/v2/exerciseinfo/?limit=100&offset=100"] = "wger-exerciseinfo-2.json",
        ["https://wger.de/api/v2/license/?limit=100"] = "wger-license.json",
    };

    private static readonly byte[] Image = TestImages.Png(2000, 1000);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.AbsoluteUri;
        HttpResponseMessage response;

        if (Pages.TryGetValue(url, out var file))
        {
            var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", file));
            response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
        else if (url.StartsWith("https://wger.de/media/") && !url.EndsWith("missing.png"))
            response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Image) };
        else
            response = new HttpResponseMessage(HttpStatusCode.NotFound);

        return Task.FromResult(response);
    }
}
