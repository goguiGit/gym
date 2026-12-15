using GymMarket.Infrastructure;
using GymMarket.Application.Exceptions;
using GymMarket.Application.Interfaces;
using GymMarket.Application.Models;
using GymMarket.Application.Services;
using Microsoft.EntityFrameworkCore;

namespace GymMarket.Api.Import.Wger;

public record ImportSummary(int Imported, int AlreadyThere, int NoSpanishOrEnglish, int ImagesSkipped);

public sealed class WgerImporter(GymMarketDbContext db, WgerClient wger, IImageProcessor images, ThumbnailUpdater thumbnails)
{
    private const int SpanishLanguageId = 4;
    private const int EnglishLanguageId = 2;
    private const int BodyweightWgerId = 7;
    private const int MaxPhotos = 5;
    private const int MaxNameLength = 200;

    public async Task<ImportSummary> ImportAsync(CancellationToken ct)
    {
        var licenses = await wger.GetLicensesAsync(ct);
        var muscles = await db.Muscles.Where(m => m.WgerId != null).ToDictionaryAsync(m => m.WgerId!.Value, m => m.Id, ct);
        var equipment = await db.Equipment.Where(e => e.WgerId != null).ToDictionaryAsync(e => e.WgerId!.Value, e => e.Id, ct);
        var bodyweight = equipment[BodyweightWgerId];
        var existing = (await db.Exercises
            .Where(e => e.Source == ExerciseSource.Wger && e.SourceId != null)
            .Select(e => e.SourceId!.Value)
            .ToListAsync(ct)).ToHashSet();

        int imported = 0, alreadyThere = 0, noText = 0, imagesSkipped = 0;

        await foreach (var item in wger.GetExercisesAsync(ct))
        {
            if (!existing.Add(item.Id)) { alreadyThere++; continue; }

            var translation = item.Translations.FirstOrDefault(t => t.Language == SpanishLanguageId)
                ?? item.Translations.FirstOrDefault(t => t.Language == EnglishLanguageId);
            if (translation is null) { noText++; continue; }

            var primary = item.Muscles.Select(m => Map(muscles, m.Id)).OfType<int>().ToList();
            int? mainMuscleId = primary.Count > 0 ? primary[0] : null;
            var secondary = primary.Skip(1)
                .Concat(item.MusclesSecondary.Select(m => Map(muscles, m.Id)).OfType<int>())
                .Where(id => id != mainMuscleId)
                .Distinct();
            var description = HtmlText.ToPlainText(translation.Description);
            var name = translation.Name.Trim();
            var now = DateTime.UtcNow;

            var exercise = new Exercise
            {
                Name = name.Length > MaxNameLength ? name[..MaxNameLength] : name,
                Description = description.Length == 0 ? null : description,
                Language = translation.Language == SpanishLanguageId ? "es" : "en",
                MainMuscleId = mainMuscleId,
                EquipmentId = item.Equipment.Select(e => Map(equipment, e.Id)).OfType<int>().FirstOrDefault(bodyweight),
                Source = ExerciseSource.Wger,
                SourceId = item.Id,
                SourceUrl = $"https://wger.de/en/exercise/{item.Id}/view-base",
                // The copied text is the translation, so its author is the one credited.
                License = LicenseName(licenses, translation.License),
                LicenseAuthor = NullIfEmpty(translation.LicenseAuthor),
                CreatedAt = now,
                UpdatedAt = now,
                SecondaryMuscles = secondary.Select(id => new ExerciseSecondaryMuscle { MuscleId = id }).ToList(),
            };

            var sortOrder = 0;
            foreach (var image in item.Images.OrderByDescending(i => i.IsMain).Take(MaxPhotos))
            {
                var photo = await TryDownloadPhotoAsync(image.Image, ct);
                if (photo is null) { imagesSkipped++; continue; }

                exercise.Media.Add(new ExerciseMedia
                {
                    Kind = MediaKind.Photo,
                    ContentType = "image/jpeg",
                    Content = photo,
                    SizeBytes = photo.Length,
                    SortOrder = sortOrder++,
                    SourceUrl = image.Image,
                    License = LicenseName(licenses, image.License),
                    LicenseAuthor = NullIfEmpty(image.LicenseAuthor),
                });
            }
            thumbnails.Refresh(exercise);

            // One save per exercise: a failure later in the run keeps what was already imported.
            db.Exercises.Add(exercise);
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
            imported++;
        }

        return new ImportSummary(imported, alreadyThere, noText, imagesSkipped);
    }

    private async Task<byte[]?> TryDownloadPhotoAsync(string url, CancellationToken ct)
    {
        try
        {
            return images.ShrinkPhoto(await wger.DownloadAsync(url, ct));
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidImageException
            || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            return null;
        }
    }

    private static int? Map(Dictionary<int, int> ids, int wgerId) => ids.TryGetValue(wgerId, out var id) ? id : null;

    private static string? LicenseName(IReadOnlyDictionary<int, WgerLicense> licenses, int id) =>
        licenses.TryGetValue(id, out var license) ? license.ShortName : null;

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
