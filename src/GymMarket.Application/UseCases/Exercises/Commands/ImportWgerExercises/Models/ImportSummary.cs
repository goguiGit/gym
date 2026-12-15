namespace GymMarket.Application.UseCases.Exercises.Commands.ImportWgerExercises.Models;

public record ImportSummary(int Imported, int AlreadyThere, int NoSpanishOrEnglish, int ImagesSkipped);
