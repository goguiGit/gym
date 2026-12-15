using System.Net.Http.Json;
using GymMarket.Application.Models;
using Shouldly;

namespace GymMarket.Api.Tests;

[Collection("api")]
public class ExerciseSearchTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly HttpClient client = factory.CreateClient();

    public Task InitializeAsync() => factory.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<PagedList<ExerciseListItem>> SearchAsync(string query) =>
        (await client.GetFromJsonAsync<PagedList<ExerciseListItem>>("/api/exercises" + query, TestData.Json))!;

    private Task SeedAsync(params string[] names) => factory.WithDbAsync(async db =>
    {
        foreach (var name in names) await TestData.AddExerciseAsync(db, name);
        return true;
    });

    [Fact]
    public async Task Search_ignores_accents_and_case()
    {
        await SeedAsync("Elevación lateral", "Sentadilla");

        var result = await SearchAsync("?q=ELEVACION");

        result.Items.Single().Name.ShouldBe("Elevación lateral");
    }

    [Theory]
    [InlineData("%25")]
    [InlineData("_")]
    public async Task Search_treats_wildcards_literally(string q)
    {
        await SeedAsync("Sentadilla");

        var result = await SearchAsync("?q=" + q);

        result.Total.ShouldBe(0);
    }

    [Fact]
    public async Task Muscle_filter_matches_main_or_secondary()
    {
        await factory.WithDbAsync(async db =>
        {
            await TestData.AddExerciseAsync(db, "A", mainMuscleId: 10);
            await TestData.AddExerciseAsync(db, "B", mainMuscleId: 1, secondary: [10]);
            await TestData.AddExerciseAsync(db, "C", mainMuscleId: 1);
            return true;
        });

        var result = await SearchAsync("?muscleId=10");

        result.Items.Select(i => i.Name).ShouldBe(["A", "B"]);
    }

    [Fact]
    public async Task Equipment_filter_keeps_only_that_equipment()
    {
        await factory.WithDbAsync(async db =>
        {
            await TestData.AddExerciseAsync(db, "A", equipmentId: 3);
            await TestData.AddExerciseAsync(db, "B", equipmentId: 1);
            return true;
        });

        var result = await SearchAsync("?equipmentId=3");

        result.Items.Select(i => i.Name).ShouldBe(["A"]);
    }

    [Fact]
    public async Task Results_are_paged_by_20_ordered_by_name()
    {
        await SeedAsync(Enumerable.Range(1, 25).Select(i => $"Ej {i:00}").Reverse().ToArray());

        var result = await SearchAsync("?page=2");

        result.Items.Count.ShouldBe(5);
        result.Total.ShouldBe(25);
        result.Page.ShouldBe(2);
        result.PageSize.ShouldBe(20);
        result.Items[0].Name.ShouldBe("Ej 21");
    }

    [Fact]
    public async Task Exercises_with_a_thumbnail_come_before_those_without()
    {
        await factory.WithDbAsync(async db =>
        {
            await TestData.AddExerciseAsync(db, "A sin foto");
            await TestData.AddExerciseAsync(db, "C con foto", media: [TestData.Media(MediaKind.Thumbnail)]);
            await TestData.AddExerciseAsync(db, "B con foto", media: [TestData.Media(MediaKind.Thumbnail)]);
            return true;
        });

        var result = await SearchAsync("");

        result.Items.Select(i => i.Name).ShouldBe(["B con foto", "C con foto", "A sin foto"]);
    }

    [Fact]
    public async Task Item_thumbnail_id_is_the_thumbnail_media()
    {
        var thumbnailId = await factory.WithDbAsync(async db =>
        {
            var withMedia = await TestData.AddExerciseAsync(db, "Con foto", media:
                [TestData.Media(MediaKind.Photo), TestData.Media(MediaKind.Thumbnail)]);
            await TestData.AddExerciseAsync(db, "Sin foto");
            return withMedia.Media.Single(m => m.Kind == MediaKind.Thumbnail).Id;
        });

        var result = await SearchAsync("");

        result.Items.Single(i => i.Name == "Con foto").ThumbnailId.ShouldBe(thumbnailId);
        result.Items.Single(i => i.Name == "Sin foto").ThumbnailId.ShouldBeNull();
    }
}
