namespace GymMarket.Api.Data;

public class Muscle
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int? WgerId { get; set; }
}

public class Equipment
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int? WgerId { get; set; }
}

public enum ExerciseLevel { Beginner, Intermediate, Advanced }

public enum ExerciseSource { Manual, Wger }

public enum MediaKind { Photo, Gif, Thumbnail }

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

public class ExerciseSecondaryMuscle
{
    public int ExerciseId { get; set; }
    public int MuscleId { get; set; }
    public Muscle Muscle { get; set; } = null!;
}

public class ExerciseMedia
{
    public int Id { get; set; }
    public int ExerciseId { get; set; }
    public MediaKind Kind { get; set; }
    public required string ContentType { get; set; }
    public required byte[] Content { get; set; }
    public int SizeBytes { get; set; }
    public int SortOrder { get; set; }
    public string? SourceUrl { get; set; }
    public string? License { get; set; }
    public string? LicenseAuthor { get; set; }
}
