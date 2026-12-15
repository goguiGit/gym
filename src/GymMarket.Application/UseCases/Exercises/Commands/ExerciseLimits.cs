namespace GymMarket.Application.UseCases.Exercises.Commands;

public static class ExerciseLimits
{
    public const int MaxPhotos = 5;
    public const long MaxPhotoBytes = 20 * 1024 * 1024;
    public const long MaxGifBytes = 10 * 1024 * 1024;
    public const string TooManyPhotos = "Máximo 5 fotos por ejercicio.";
}
