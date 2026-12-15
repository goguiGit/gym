using GymMarket.Application.Interfaces;
using GymMarket.Application.Services;

namespace GymMarket.Application.UseCases.Exercises.Commands.UpdateExercise;

public sealed class UpdateExerciseCommandHandler(
    IExerciseRepository exercises, IUnitOfWork unitOfWork, IImageProcessor images, ThumbnailUpdater thumbnails)
    : IRequestHandler<UpdateExerciseCommand, Result<ExerciseDetail>>
{
    public async Task<Result<ExerciseDetail>> Handle(UpdateExerciseCommand request, CancellationToken cancellationToken)
    {
        var exercise = await exercises.FindWithMediaAsync(request.Id, cancellationToken);
        if (exercise is null) return Result.NotFound();

        var removed = exercise.Media
            .Where(m => m.Kind != MediaKind.Thumbnail && request.RemoveMediaIds.Contains(m.Id))
            .ToList();
        var keptPhotos = exercise.Media.Count(m => m.Kind == MediaKind.Photo && !removed.Contains(m));
        if (keptPhotos + request.Photos.Count > ExerciseLimits.MaxPhotos)
        {
            return Result.Invalid(new ValidationError
            {
                Identifier = nameof(request.Photos),
                ErrorMessage = ExerciseLimits.TooManyPhotos,
            });
        }

        if (request.Gif is not null) removed.AddRange(exercise.Media.Where(m => m.Kind == MediaKind.Gif && !removed.Contains(m)));
        foreach (var media in removed) exercise.Media.Remove(media);

        request.ApplyFieldsTo(exercise);
        request.AddMediaTo(exercise, images);
        if (removed.Count > 0 || request.Photos.Count > 0 || request.Gif is not null) thumbnails.Refresh(exercise);
        exercise.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveEntitiesAsync(cancellationToken);

        var detail = await exercises.FindDetailAsync(exercise.Id, cancellationToken);
        return detail is null ? Result.NotFound() : detail;
    }
}
