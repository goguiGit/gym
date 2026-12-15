using GymMarket.Application.Interfaces;
using GymMarket.Application.Services;

namespace GymMarket.Application.UseCases.Exercises.Commands.CreateExercise;

public sealed class CreateExerciseCommandHandler(
    IExerciseRepository exercises, IUnitOfWork unitOfWork, IImageProcessor images, ThumbnailUpdater thumbnails)
    : IRequestHandler<CreateExerciseCommand, Result<ExerciseDetail>>
{
    public async Task<Result<ExerciseDetail>> Handle(CreateExerciseCommand request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var exercise = new Exercise
        {
            Name = request.Name!,
            Language = request.Language!,
            Source = ExerciseSource.Manual,
            CreatedAt = now,
            UpdatedAt = now,
        };
        request.ApplyFieldsTo(exercise);
        request.AddMediaTo(exercise, images);
        thumbnails.Refresh(exercise);

        exercises.Add(exercise);
        await unitOfWork.SaveEntitiesAsync(cancellationToken);

        var detail = await exercises.FindDetailAsync(exercise.Id, cancellationToken);
        return detail is null ? Result.NotFound() : detail;
    }
}
