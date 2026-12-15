namespace GymMarket.Domain.Entities;

public class ExerciseSecondaryMuscle
{
    public int ExerciseId { get; set; }
    public int MuscleId { get; set; }
    public Muscle Muscle { get; set; } = null!;
}
