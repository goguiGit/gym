namespace GymMarket.Application.UseCases.Exercises.Commands.ImportWgerExercises.Models;

public record WgerPage<T>(string? Next, IReadOnlyList<T> Results);

public record WgerRef(int Id);

public record WgerTranslation(string Name, string? Description, int Language, int License, string? LicenseAuthor);

public record WgerImage(string Image, bool IsMain, int License, string? LicenseAuthor);

public record WgerExercise(
    int Id,
    IReadOnlyList<WgerRef> Muscles,
    IReadOnlyList<WgerRef> MusclesSecondary,
    IReadOnlyList<WgerRef> Equipment,
    IReadOnlyList<WgerImage> Images,
    IReadOnlyList<WgerTranslation> Translations);

public record WgerLicense(int Id, string ShortName);
