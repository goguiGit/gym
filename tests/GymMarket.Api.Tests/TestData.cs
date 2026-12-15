using System.Text.Json;
using System.Text.Json.Serialization;
using GymMarket.Infrastructure;

namespace GymMarket.Api.Tests;

public static class TestData
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static async Task<Exercise> AddExerciseAsync(
        GymMarketDbContext db, string name, int? mainMuscleId = 10, int equipmentId = 3, int[]? secondary = null,
        params ExerciseMedia[] media)
    {
        var exercise = new Exercise
        {
            Name = name,
            Description = "Paso 1",
            Language = "es",
            MainMuscleId = mainMuscleId,
            EquipmentId = equipmentId,
            Source = ExerciseSource.Manual,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            SecondaryMuscles = (secondary ?? []).Select(id => new ExerciseSecondaryMuscle { MuscleId = id }).ToList(),
            Media = media.ToList(),
        };
        db.Exercises.Add(exercise);
        await db.SaveChangesAsync();
        return exercise;
    }

    public static ExerciseMedia Media(MediaKind kind, int sortOrder = 0, byte[]? content = null)
    {
        content ??= [1, 2, 3];
        return new ExerciseMedia
        {
            Kind = kind,
            ContentType = kind == MediaKind.Gif ? "image/gif" : "image/jpeg",
            Content = content,
            SizeBytes = content.Length,
            SortOrder = sortOrder,
        };
    }
}
