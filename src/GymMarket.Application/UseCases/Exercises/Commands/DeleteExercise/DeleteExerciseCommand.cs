namespace GymMarket.Application.UseCases.Exercises.Commands.DeleteExercise;

public sealed record DeleteExerciseCommand(int Id) : IRequest<Result>;
