namespace GymMarket.Application.UseCases.Exercises.Commands.DeleteExercise;

public sealed class DeleteExerciseCommandHandler(IExerciseRepository exercises)
    : IRequestHandler<DeleteExerciseCommand, Result>
{
    public async Task<Result> Handle(DeleteExerciseCommand request, CancellationToken cancellationToken) =>
        await exercises.DeleteAsync(request.Id, cancellationToken) ? Result.NoContent() : Result.NotFound();
}
