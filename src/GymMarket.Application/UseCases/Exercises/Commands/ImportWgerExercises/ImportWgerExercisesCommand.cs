using GymMarket.Application.UseCases.Exercises.Commands.ImportWgerExercises.Models;

namespace GymMarket.Application.UseCases.Exercises.Commands.ImportWgerExercises;

public sealed record ImportWgerExercisesCommand : IRequest<Result<ImportSummary>>;
