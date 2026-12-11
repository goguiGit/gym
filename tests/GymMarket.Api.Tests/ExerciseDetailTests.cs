using System.Net;
using System.Net.Http.Json;
using GymMarket.Api.Data;
using GymMarket.Api.Features.Exercises;
using Shouldly;

namespace GymMarket.Api.Tests;

[Collection("api")]
public class ExerciseDetailTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly HttpClient client = factory.CreateClient();

    public Task InitializeAsync() => factory.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Detail_lists_photos_by_sort_order_gif_and_provenance()
    {
        var exercise = await factory.WithDbAsync(async db =>
        {
            var e = await TestData.AddExerciseAsync(db, "Sentadilla", media:
                [TestData.Media(MediaKind.Photo, sortOrder: 1), TestData.Media(MediaKind.Photo, sortOrder: 0), TestData.Media(MediaKind.Gif)]);
            e.Source = ExerciseSource.Wger;
            e.SourceId = 1001;
            e.License = "CC-BY-SA 4";
            await db.SaveChangesAsync();
            return e;
        });

        var detail = await client.GetFromJsonAsync<ExerciseDetail>($"/api/exercises/{exercise.Id}", TestData.Json);

        var firstPhotoId = exercise.Media.Single(m => m.Kind == MediaKind.Photo && m.SortOrder == 0).Id;
        detail!.Photos.Select(p => p.Id).First().ShouldBe(firstPhotoId);
        detail.Photos.Count.ShouldBe(2);
        detail.Gif.ShouldNotBeNull();
        detail.Provenance.Source.ShouldBe(ExerciseSource.Wger);
        detail.Provenance.License.ShouldBe("CC-BY-SA 4");
    }

    [Fact]
    public async Task Unknown_exercise_returns_404()
    {
        var response = await client.GetAsync("/api/exercises/999999");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
