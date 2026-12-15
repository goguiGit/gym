using GymMarket.Domain.Enums;

namespace GymMarket.Domain.Entities;

public class Exercise
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public required string Language { get; set; }
    public int? MainMuscleId { get; set; }
    public Muscle? MainMuscle { get; set; }
    public int EquipmentId { get; set; }
    public Equipment Equipment { get; set; } = null!;
    public ExerciseLevel? Level { get; set; }
    public ExerciseSource Source { get; set; }
    public int? SourceId { get; set; }
    public string? SourceUrl { get; set; }
    public string? License { get; set; }
    public string? LicenseAuthor { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<ExerciseSecondaryMuscle> SecondaryMuscles { get; set; } = [];
    public List<ExerciseMedia> Media { get; set; } = [];
}
