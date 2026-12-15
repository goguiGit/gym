using System.Net;
using System.Net.Http.Json;
using GymMarket.Application.Models;
using GymMarket.Application.Services;
using GymMarket.Application.UseCases.Exercises.Commands;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace GymMarket.Api.Tests;

[Collection("api")]
public class ExerciseWriteTests(ApiFactory factory) : IAsyncLifetime
{
    private record Problem(Dictionary<string, string[]> Errors);

    public Task InitializeAsync() => factory.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<Dictionary<string, string[]>> ErrorsAsync(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        return (await response.Content.ReadFromJsonAsync<Problem>(TestData.Json))!.Errors;
    }

    private static async Task<ExerciseDetail> DetailAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ExerciseDetail>(TestData.Json))!;

    [Fact]
    public async Task Writes_without_login_return_401()
    {
        var response = await factory.CreateClient().PostAsync("/api/exercises", TestForms.Exercise());

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Create_stores_shrunk_photo_gif_as_is_and_thumbnail()
    {
        var client = await factory.CreateAdminClientAsync();
        var gif = TestImages.Gif(300, 300, frames: 2);

        var response = await client.PostAsync("/api/exercises",
            TestForms.Exercise().WithPhoto(TestImages.Png(3000, 2000)).WithGif(gif));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var detail = await DetailAsync(response);
        response.Headers.Location!.ToString().ShouldBe($"/api/exercises/{detail.Id}");
        var photo = await client.GetByteArrayAsync($"/api/media/{detail.Photos.Single().Id}");
        ImageSignature.Detect(photo).ShouldBe(ImageKind.Jpeg);
        TestImages.Size(photo).W.ShouldBe(1600);
        (await client.GetByteArrayAsync($"/api/media/{detail.Gif!.Id}")).ShouldBe(gif);
        detail.ThumbnailId.ShouldNotBeNull();
    }

    [Fact]
    public async Task Create_with_missing_fields_returns_spanish_errors()
    {
        var client = await factory.CreateAdminClientAsync();

        var errors = await ErrorsAsync(await client.PostAsync("/api/exercises", TestForms.Exercise(name: "", mainMuscleId: null)));

        errors["name"].ShouldBe(["El nombre es obligatorio."]);
        errors["mainMuscleId"].ShouldBe(["Elige el músculo principal."]);
    }

    [Fact]
    public async Task Create_rejects_a_gif_sent_as_photo()
    {
        var client = await factory.CreateAdminClientAsync();

        var errors = await ErrorsAsync(await client.PostAsync("/api/exercises",
            TestForms.Exercise().WithPhoto(TestImages.Gif(10, 10, frames: 1), "anim.gif")));

        errors["photos"].ShouldBe(["La foto anim.gif no es JPEG, PNG, WebP ni HEIC."]);
    }

    [Fact]
    public async Task Create_rejects_truncated_gif_with_400()
    {
        var client = await factory.CreateAdminClientAsync();
        var gif = TestImages.Gif(300, 300, frames: 2);

        var errors = await ErrorsAsync(await client.PostAsync("/api/exercises",
            TestForms.Exercise().WithGif(gif[..(gif.Length * 4 / 10)])));

        errors["gif"].ShouldBe(["El GIF no se puede leer."]);
    }

    // TestServer ignores Kestrel's body limit, so this one runs on real Kestrel.
    [Fact]
    public async Task Kestrel_reads_the_largest_upload_the_limits_allow()
    {
        await using var kestrel = new ApiFactory();
        kestrel.UseKestrel(0);
        var client = await kestrel.CreateAdminClientAsync();
        static byte[] Junk(byte[] header, long size)
        {
            var data = new byte[size];
            header.CopyTo(data, 0);
            return data;
        }
        var form = TestForms.Exercise();
        for (var i = 0; i < ExerciseLimits.MaxPhotos; i++)
            form.WithPhoto(Junk([0xFF, 0xD8, 0xFF], ExerciseLimits.MaxPhotoBytes), $"foto{i}.jpg");
        form.WithGif(Junk("GIF89a"u8.ToArray(), ExerciseLimits.MaxGifBytes));

        var errors = await ErrorsAsync(await client.PostAsync("/api/exercises", form));

        errors["gif"].ShouldBe(["El GIF no se puede leer."]);
    }

    [Fact]
    public async Task Create_rejects_corrupt_photo_with_400()
    {
        var client = await factory.CreateAdminClientAsync();
        var corrupt = new byte[] { 0xFF, 0xD8, 0xFF }.Concat(Enumerable.Repeat((byte)0x42, 500)).ToArray();

        var errors = await ErrorsAsync(await client.PostAsync("/api/exercises",
            TestForms.Exercise().WithPhoto(corrupt, "rota.jpg")));

        errors["photos"].ShouldBe(["La foto rota.jpg no se puede leer."]);
    }

    [Fact]
    public async Task Create_rejects_photo_over_20_MB()
    {
        var client = await factory.CreateAdminClientAsync();
        var big = new byte[20 * 1024 * 1024 + 1];
        big[0] = 0xFF; big[1] = 0xD8; big[2] = 0xFF;

        var errors = await ErrorsAsync(await client.PostAsync("/api/exercises",
            TestForms.Exercise().WithPhoto(big, "grande.jpg")));

        errors["photos"].ShouldBe(["La foto grande.jpg supera 20 MB."]);
    }

    [Fact]
    public async Task Update_rejects_more_than_5_photos_in_total()
    {
        var id = await factory.WithDbAsync(async db =>
        {
            var photos = Enumerable.Range(0, 4)
                .Select(i => TestData.Media(MediaKind.Photo, sortOrder: i, content: TestImages.Png(10, 10))).ToArray();
            return (await TestData.AddExerciseAsync(db, "Sentadilla", media: photos)).Id;
        });
        var client = await factory.CreateAdminClientAsync();

        var errors = await ErrorsAsync(await client.PutAsync($"/api/exercises/{id}",
            TestForms.Exercise().WithPhoto(TestImages.Png(20, 20)).WithPhoto(TestImages.Png(20, 20))));

        errors["photos"].ShouldBe(["Máximo 5 fotos por ejercicio."]);
        var count = await factory.WithDbAsync(db => db.ExerciseMedia.CountAsync(m => m.ExerciseId == id && m.Kind == MediaKind.Photo));
        count.ShouldBe(4);
    }

    [Fact]
    public async Task Update_removing_last_photo_rebuilds_thumbnail_from_gif()
    {
        var client = await factory.CreateAdminClientAsync();
        var created = await DetailAsync(await client.PostAsync("/api/exercises",
            TestForms.Exercise().WithPhoto(TestImages.Png(100, 100)).WithGif(TestImages.Gif(50, 50, frames: 2))));

        var updated = await DetailAsync(await client.PutAsync($"/api/exercises/{created.Id}",
            TestForms.Exercise().WithRemoved(created.Photos.Single().Id)));

        updated.Photos.ShouldBeEmpty();
        updated.ThumbnailId.ShouldNotBeNull();
        updated.ThumbnailId.ShouldNotBe(created.ThumbnailId);
    }

    [Fact]
    public async Task Update_keeps_provenance_of_imported_exercise()
    {
        var id = await factory.WithDbAsync(async db =>
        {
            var e = await TestData.AddExerciseAsync(db, "Swing");
            e.Source = ExerciseSource.Wger;
            e.SourceId = 9;
            e.License = "CC-BY-SA 4";
            e.LicenseAuthor = "deusinvictus";
            await db.SaveChangesAsync();
            return e.Id;
        });
        var client = await factory.CreateAdminClientAsync();

        var updated = await DetailAsync(await client.PutAsync($"/api/exercises/{id}", TestForms.Exercise(name: "Swing ruso")));

        updated.Name.ShouldBe("Swing ruso");
        updated.Provenance.ShouldBe(new ProvenanceInfo(ExerciseSource.Wger, null, "CC-BY-SA 4", "deusinvictus"));
    }

    [Fact]
    public async Task Update_with_missing_fields_returns_spanish_errors()
    {
        var id = await factory.WithDbAsync(async db => (await TestData.AddExerciseAsync(db, "Sentadilla")).Id);
        var client = await factory.CreateAdminClientAsync();

        var errors = await ErrorsAsync(await client.PutAsync($"/api/exercises/{id}", TestForms.Exercise(name: "")));

        errors["name"].ShouldBe(["El nombre es obligatorio."]);
    }

    [Fact]
    public async Task Update_of_an_unknown_exercise_returns_404_without_validating_the_form()
    {
        var client = await factory.CreateAdminClientAsync();

        var response = await client.PutAsync("/api/exercises/999999", TestForms.Exercise(name: ""));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_removes_exercise_and_its_media()
    {
        var client = await factory.CreateAdminClientAsync();
        var created = await DetailAsync(await client.PostAsync("/api/exercises", TestForms.Exercise().WithPhoto(TestImages.Png(50, 50))));

        (await client.DeleteAsync($"/api/exercises/{created.Id}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await client.GetAsync($"/api/exercises/{created.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.GetAsync($"/api/media/{created.Photos.Single().Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
