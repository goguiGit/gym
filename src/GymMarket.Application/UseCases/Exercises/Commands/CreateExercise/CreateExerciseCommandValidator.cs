using GymMarket.Application.Interfaces;

namespace GymMarket.Application.UseCases.Exercises.Commands.CreateExercise;

public sealed class CreateExerciseCommandValidator(IMuscleRepository muscles, IEquipmentRepository equipment, IImageProcessor images)
    : ExerciseCommandValidator<CreateExerciseCommand>(muscles, equipment, images);
