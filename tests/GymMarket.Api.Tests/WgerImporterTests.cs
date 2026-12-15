using GymMarket.Application.Exceptions;
using GymMarket.Application.Interfaces;
using GymMarket.Application.Models;
using GymMarket.Application.Services;
using GymMarket.Application.UseCases.Exercises.Commands.ImportWgerExercises;
using GymMarket.Application.UseCases.Exercises.Commands.ImportWgerExercises.Models;
using GymMarket.Infrastructure.Repositories;
using GymMarket.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace GymMarket.Api.Tests;

[Collection("api")]
public class WgerImporterTests(ApiFactory factory) : IAsyncLifetime
{
    public Task InitializeAsync() => factory.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private Task<ImportSummary> ImportAsync() => factory.WithDbAsync(async db =>
    {
        var client = new WgerClient(new HttpClient(new FakeWgerHandler()) { BaseAddress = new Uri(WgerClient.BaseUrl) });
        var images = new ImageProcessor();
        var handler = new ImportWgerExercisesCommandHandler(
            new ExerciseRepository(db), new MuscleRepository(db), new EquipmentRepository(db),
            client, images, new ThumbnailUpdater(images));

        return (await handler.Handle(new ImportWgerExercisesCommand(), CancellationToken.None)).Value;
    });

    private Task<Exercise> LoadAsync(int sourceId) => factory.WithDbAsync(db => db.Exercises
        .Include(e => e.SecondaryMuscles)
        .Include(e => e.Media)
        .SingleAsync(e => e.SourceId == sourceId));

    [Fact]
    public async Task Imports_every_page_and_reports_summary()
    {
        var summary = await ImportAsync();

        summary.ShouldBe(new ImportSummary(Imported: 3, AlreadyThere: 0, NoSpanishOrEnglish: 1, ImagesSkipped: 2));
    }

    [Fact]
    public async Task Maps_spanish_text_muscles_equipment_and_license()
    {
        await ImportAsync();

        var squat = await LoadAsync(1001);
        squat.Name.ShouldBe("Sentadilla");
        squat.Language.ShouldBe("es");
        squat.Description.ShouldBe("Ponte de pie.\n- Baja.\n- Sube.");
        squat.MainMuscleId.ShouldBe(10);
        squat.SecondaryMuscles.Select(s => s.MuscleId).ShouldBe([8, 6], ignoreOrder: true);
        squat.EquipmentId.ShouldBe(3);
        squat.Source.ShouldBe(ExerciseSource.Wger);
        squat.License.ShouldBe("CC-BY-SA 4");
        squat.LicenseAuthor.ShouldBe("es-author");
        squat.SourceUrl.ShouldBe("https://wger.de/en/exercise/1001/view-base");
    }

    [Fact]
    public async Task Falls_back_to_english()
    {
        await ImportAsync();

        var curl = await LoadAsync(1002);
        curl.Name.ShouldBe("Barbell curl");
        curl.Language.ShouldBe("en");
    }

    [Fact]
    public async Task Skips_images_hosted_outside_wger()
    {
        await ImportAsync();

        (await LoadAsync(1002)).Media.ShouldBeEmpty();
    }

    [Fact]
    public async Task Ignores_unknown_ids_and_defaults_to_bodyweight()
    {
        await ImportAsync();

        var mystery = await LoadAsync(1004);
        mystery.MainMuscleId.ShouldBeNull();
        mystery.EquipmentId.ShouldBe(7);
        mystery.Description.ShouldBeNull();
        mystery.LicenseAuthor.ShouldBeNull();
        mystery.Media.ShouldBeEmpty();
    }

    [Fact]
    public async Task Stores_main_image_first_with_its_license_and_a_thumbnail()
    {
        await ImportAsync();

        var squat = await LoadAsync(1001);
        var photos = squat.Media.Where(m => m.Kind == MediaKind.Photo).OrderBy(m => m.SortOrder).ToList();
        photos.Count.ShouldBe(2);
        photos[0].SourceUrl.ShouldBe("https://wger.de/media/exercise-images/1001/main.png");
        photos[0].License.ShouldBe("CC-BY-SA 3");
        photos[0].LicenseAuthor.ShouldBeNull();
        photos[1].LicenseAuthor.ShouldBe("someone");
        ImageSignature.Detect(photos[0].Content).ShouldBe(ImageKind.Jpeg);
        TestImages.Size(photos[0].Content).ShouldBe((1600, 800));
        squat.Media.Count(m => m.Kind == MediaKind.Thumbnail).ShouldBe(1);
    }

    [Fact]
    public async Task Second_run_neither_duplicates_nor_overwrites()
    {
        await ImportAsync();
        await factory.WithDbAsync(db => db.Exercises.Where(e => e.SourceId == 1001)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Name, "Mi sentadilla")));

        var summary = await ImportAsync();

        summary.Imported.ShouldBe(0);
        summary.AlreadyThere.ShouldBe(3);
        (await factory.WithDbAsync(db => db.Exercises.CountAsync())).ShouldBe(3);
        (await LoadAsync(1001)).Name.ShouldBe("Mi sentadilla");
    }
}
