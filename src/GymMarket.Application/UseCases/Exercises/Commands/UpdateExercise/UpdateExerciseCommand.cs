namespace GymMarket.Application.UseCases.Exercises.Commands.UpdateExercise;

public sealed record UpdateExerciseCommand : ExerciseCommand
{
    public int Id { get; init; }
    public IReadOnlyList<int> RemoveMediaIds { get; init; } = [];
}
