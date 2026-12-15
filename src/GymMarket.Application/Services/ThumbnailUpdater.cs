using GymMarket.Application.Interfaces;

namespace GymMarket.Application.Services;

public sealed class ThumbnailUpdater(IImageProcessor images)
{
    public void Refresh(Exercise exercise)
    {
        exercise.Media.RemoveAll(m => m.Kind == MediaKind.Thumbnail);

        var source = exercise.Media.Where(m => m.Kind == MediaKind.Photo).OrderBy(m => m.SortOrder).FirstOrDefault()
            ?? exercise.Media.FirstOrDefault(m => m.Kind == MediaKind.Gif);
        if (source is null) return;

        var thumbnail = images.MakeThumbnail(source.Content);
        exercise.Media.Add(new ExerciseMedia
        {
            Kind = MediaKind.Thumbnail,
            ContentType = "image/jpeg",
            Content = thumbnail,
            SizeBytes = thumbnail.Length,
        });
    }
}
