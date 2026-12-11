using System.Net;
using GymMarket.Api.Data;
using Shouldly;

namespace GymMarket.Api.Tests;

[Collection("api")]
public class MediaEndpointsTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly HttpClient client = factory.CreateClient();

    public Task InitializeAsync() => factory.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private Task<int> AddPhotoAsync(byte[] content) => factory.WithDbAsync(async db =>
    {
        var e = await TestData.AddExerciseAsync(db, "Sentadilla", media: [TestData.Media(MediaKind.Photo, content: content)]);
        return e.Media[0].Id;
    });

    [Fact]
    public async Task Media_returns_bytes_type_and_cache_headers()
    {
        byte[] content = [9, 8, 7, 6];
        var id = await AddPhotoAsync(content);

        var response = await client.GetAsync($"/api/media/{id}");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsByteArrayAsync()).ShouldBe(content);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("image/jpeg");
        response.Headers.ETag!.Tag.ShouldBe($"\"{id}\"");
        response.Headers.CacheControl!.ToString().ShouldContain("immutable");
    }

    [Fact]
    public async Task Media_with_matching_etag_returns_304()
    {
        var id = await AddPhotoAsync([1, 2]);
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/media/{id}");
        request.Headers.IfNoneMatch.ParseAdd($"\"{id}\"");

        var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.NotModified);
    }

    [Fact]
    public async Task Unknown_media_returns_404()
    {
        var response = await client.GetAsync("/api/media/999999");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
