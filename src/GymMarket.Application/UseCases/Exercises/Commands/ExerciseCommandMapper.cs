using GymMarket.Application.Interfaces;

namespace GymMarket.Application.UseCases.Exercises.Commands;

internal static class ExerciseCommandMapper
{
    // Provenance (Source, SourceId, SourceUrl, License, LicenseAuthor) is never touched here:
    // an edited wger exercise is an adaptation that still credits its author.
    public static void ApplyFieldsTo(this ExerciseCommand command, Exercise exercise)
    {
        command.TryGetLevel(out var level);
        var secondaryMuscleIds = command.SecondaryMuscleIdsWithoutMain();

        exercise.Name = command.Name!.Trim();
        exercise.Description = command.Description!.Trim();
        exercise.Language = command.Language!;
        exercise.MainMuscleId = command.MainMuscleId;
        exercise.EquipmentId = command.EquipmentId!.Value;
        exercise.Level = level;

        exercise.SecondaryMuscles.RemoveAll(s => !secondaryMuscleIds.Contains(s.MuscleId));
        foreach (var muscleId in secondaryMuscleIds.Where(id => exercise.SecondaryMuscles.All(s => s.MuscleId != id)))
            exercise.SecondaryMuscles.Add(new ExerciseSecondaryMuscle { MuscleId = muscleId });
    }

    public static void AddMediaTo(this ExerciseCommand command, Exercise exercise, IImageProcessor images)
    {
        var nextOrder = exercise.Media.Where(m => m.Kind == MediaKind.Photo).Select(m => m.SortOrder + 1).DefaultIfEmpty(0).Max();
        foreach (var photo in command.Photos)
        {
            var content = images.ShrinkPhoto(photo.Content);
            exercise.Media.Add(new ExerciseMedia
            {
                Kind = MediaKind.Photo,
                ContentType = "image/jpeg",
                Content = content,
                SizeBytes = content.Length,
                SortOrder = nextOrder++,
            });
        }

        if (command.Gif is { } gif)
        {
            exercise.Media.Add(new ExerciseMedia
            {
                Kind = MediaKind.Gif,
                ContentType = "image/gif",
                Content = gif.Content,
                SizeBytes = gif.Content.Length,
            });
        }
    }
}
