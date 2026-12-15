using GymMarket.Application.Interfaces;

namespace GymMarket.Application.UseCases.Exercises.Commands.UpdateExercise;

public sealed class UpdateExerciseCommandValidator(IMuscleRepository muscles, IEquipmentRepository equipment, IImageProcessor images)
    : ExerciseCommandValidator<UpdateExerciseCommand>(muscles, equipment, images);
