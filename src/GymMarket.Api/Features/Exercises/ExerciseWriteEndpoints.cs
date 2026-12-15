using GymMarket.Infrastructure;
using GymMarket.Api.Features.Auth;
using GymMarket.Api.Media;
using GymMarket.Application.Interfaces.Repositories;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

namespace GymMarket.Api.Features.Exercises;

public static class ExerciseWriteEndpoints
{
    // Every photo and the GIF at their limits, plus 1 MiB for the text fields and multipart framing.
    public const long MaxRequestBytes =
        ExerciseFormReader.MaxPhotos * ExerciseFormReader.MaxPhotoBytes + ExerciseFormReader.MaxGifBytes + 1024 * 1024;

    public static void MapExerciseWriteEndpoints(this IEndpointRouteBuilder app)
    {
        // Antiforgery is off: the admin cookie is SameSite=Strict, so other sites cannot send it.
        var group = app.MapGroup("/api/exercises")
            .RequireAuthorization(AuthEndpoints.AdminPolicy)
            .DisableAntiforgery();

        group.MapPost("", CreateAsync);
        group.MapPut("/{id:int}", UpdateAsync);
        group.MapDelete("/{id:int}", async (int id, GymMarketDbContext db) =>
            await db.Exercises.Where(e => e.Id == id).ExecuteDeleteAsync() == 0 ? Results.NotFound() : Results.NoContent());
    }

    private static async Task<IResult> CreateAsync(
        HttpRequest request, GymMarketDbContext db, ImageProcessor images, ThumbnailUpdater thumbnails, IExerciseRepository exercises)
    {
        AllowLargeBody(request.HttpContext);
        var (form, errors) = await ExerciseFormReader.ReadAsync(request, db, images);
        if (form is null) return Results.ValidationProblem(errors);

        var now = DateTime.UtcNow;
        var exercise = new Exercise
        {
            Name = form.Name,
            Language = form.Language,
            Source = ExerciseSource.Manual,
            CreatedAt = now,
            UpdatedAt = now,
        };
        ApplyFields(exercise, form);
        AddMedia(exercise, form);
        thumbnails.Refresh(exercise);

        db.Exercises.Add(exercise);
        await db.SaveChangesAsync();
        return Results.Created($"/api/exercises/{exercise.Id}", await exercises.FindDetailAsync(exercise.Id, CancellationToken.None));
    }

    private static async Task<IResult> UpdateAsync(
        int id, HttpRequest request, GymMarketDbContext db, ImageProcessor images, ThumbnailUpdater thumbnails, IExerciseRepository exercises)
    {
        var exercise = await db.Exercises
            .Include(e => e.SecondaryMuscles)
            .Include(e => e.Media)
            .AsSplitQuery()
            .SingleOrDefaultAsync(e => e.Id == id);
        if (exercise is null) return Results.NotFound();

        AllowLargeBody(request.HttpContext);
        var (form, errors) = await ExerciseFormReader.ReadAsync(request, db, images);
        if (form is null) return Results.ValidationProblem(errors);

        var removed = exercise.Media
            .Where(m => m.Kind != MediaKind.Thumbnail && form.RemoveMediaIds.Contains(m.Id))
            .ToList();
        var keptPhotos = exercise.Media.Count(m => m.Kind == MediaKind.Photo && !removed.Contains(m));
        if (keptPhotos + form.Photos.Count > ExerciseFormReader.MaxPhotos)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["photos"] = [ExerciseFormReader.TooManyPhotos] });

        if (form.Gif is not null) removed.AddRange(exercise.Media.Where(m => m.Kind == MediaKind.Gif && !removed.Contains(m)));
        foreach (var media in removed) exercise.Media.Remove(media);

        ApplyFields(exercise, form);
        AddMedia(exercise, form);
        if (removed.Count > 0 || form.Photos.Count > 0 || form.Gif is not null) thumbnails.Refresh(exercise);
        exercise.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return Results.Ok(await exercises.FindDetailAsync(exercise.Id, CancellationToken.None));
    }

    // Provenance (Source, SourceId, SourceUrl, License, LicenseAuthor) is never touched here:
    // an edited wger exercise is an adaptation that still credits its author.
    private static void ApplyFields(Exercise exercise, ExerciseForm form)
    {
        exercise.Name = form.Name;
        exercise.Description = form.Description;
        exercise.Language = form.Language;
        exercise.MainMuscleId = form.MainMuscleId;
        exercise.EquipmentId = form.EquipmentId;
        exercise.Level = form.Level;

        exercise.SecondaryMuscles.RemoveAll(s => !form.SecondaryMuscleIds.Contains(s.MuscleId));
        foreach (var muscleId in form.SecondaryMuscleIds.Where(id => exercise.SecondaryMuscles.All(s => s.MuscleId != id)))
            exercise.SecondaryMuscles.Add(new ExerciseSecondaryMuscle { MuscleId = muscleId });
    }

    private static void AddMedia(Exercise exercise, ExerciseForm form)
    {
        var nextOrder = exercise.Media.Where(m => m.Kind == MediaKind.Photo).Select(m => m.SortOrder + 1).DefaultIfEmpty(0).Max();
        foreach (var photo in form.Photos)
        {
            exercise.Media.Add(new ExerciseMedia
            {
                Kind = MediaKind.Photo,
                ContentType = "image/jpeg",
                Content = photo,
                SizeBytes = photo.Length,
                SortOrder = nextOrder++,
            });
        }

        if (form.Gif is { } gif)
        {
            exercise.Media.Add(new ExerciseMedia
            {
                Kind = MediaKind.Gif,
                ContentType = "image/gif",
                Content = gif,
                SizeBytes = gif.Length,
            });
        }
    }

    private static void AllowLargeBody(HttpContext http)
    {
        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
            limit.MaxRequestBodySize = MaxRequestBytes;
    }
}
