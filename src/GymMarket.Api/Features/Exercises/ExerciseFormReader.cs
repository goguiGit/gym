using GymMarket.Infrastructure;
using GymMarket.Api.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Primitives;

namespace GymMarket.Api.Features.Exercises;

public sealed class ExerciseForm
{
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required string Language { get; init; }
    public required int MainMuscleId { get; init; }
    public required IReadOnlyList<int> SecondaryMuscleIds { get; init; }
    public required int EquipmentId { get; init; }
    public ExerciseLevel? Level { get; init; }
    public required IReadOnlyList<byte[]> Photos { get; init; }
    public byte[]? Gif { get; init; }
    public required IReadOnlyList<int> RemoveMediaIds { get; init; }
}

public static class ExerciseFormReader
{
    public const int MaxPhotos = 5;
    public const long MaxPhotoBytes = 20 * 1024 * 1024;
    public const long MaxGifBytes = 10 * 1024 * 1024;
    public const string TooManyPhotos = "Máximo 5 fotos por ejercicio.";

    private static readonly ImageKind[] PhotoKinds = [ImageKind.Jpeg, ImageKind.Png, ImageKind.WebP, ImageKind.Heic];

    public static async Task<(ExerciseForm? Form, Dictionary<string, string[]> Errors)> ReadAsync(
        HttpRequest request, GymMarketDbContext db, ImageProcessor images)
    {
        var form = await request.ReadFormAsync();
        var errors = new Dictionary<string, List<string>>();
        void Error(string key, string message)
        {
            if (!errors.TryGetValue(key, out var list)) errors[key] = list = [];
            list.Add(message);
        }

        var name = form["name"].ToString().Trim();
        if (name.Length == 0) Error("name", "El nombre es obligatorio.");
        else if (name.Length > 200) Error("name", "El nombre no puede superar 200 caracteres.");

        var description = form["description"].ToString().Trim();
        if (description.Length == 0) Error("description", "La descripción es obligatoria.");

        var language = form["language"].ToString();
        if (language is not ("es" or "en")) Error("language", "Idioma no válido.");

        var mainMuscleId = ParseInt(form["mainMuscleId"]);
        if (mainMuscleId is null || !await db.Muscles.AnyAsync(m => m.Id == mainMuscleId))
            Error("mainMuscleId", "Elige el músculo principal.");

        var secondaryRaw = form["secondaryMuscleIds"];
        var secondary = secondaryRaw.Select(ParseInt).ToList();
        var secondaryIds = secondary.OfType<int>().Distinct().Where(id => id != mainMuscleId).ToList();
        if (secondary.Contains(null) || await db.Muscles.CountAsync(m => secondaryIds.Contains(m.Id)) != secondaryIds.Count)
            Error("secondaryMuscleIds", "Hay músculos secundarios que no existen.");

        var equipmentId = ParseInt(form["equipmentId"]);
        if (equipmentId is null || !await db.Equipment.AnyAsync(e => e.Id == equipmentId))
            Error("equipmentId", "Elige el equipamiento.");

        ExerciseLevel? level = null;
        var levelRaw = form["level"].ToString();
        if (levelRaw.Length > 0)
        {
            if (Enum.TryParse<ExerciseLevel>(levelRaw, out var parsed) && Enum.IsDefined(parsed)) level = parsed;
            else Error("level", "Nivel no válido.");
        }

        var photos = new List<byte[]>();
        var photoFiles = form.Files.GetFiles("photos");
        if (photoFiles.Count > MaxPhotos) Error("photos", TooManyPhotos);
        else
        {
            foreach (var file in photoFiles)
            {
                if (file.Length > MaxPhotoBytes) { Error("photos", $"La foto {file.FileName} supera 20 MB."); continue; }
                var bytes = await ReadAllAsync(file);
                if (ImageProcessor.Detect(bytes) is not { } kind || !PhotoKinds.Contains(kind))
                {
                    Error("photos", $"La foto {file.FileName} no es JPEG, PNG, WebP ni HEIC.");
                    continue;
                }
                try { photos.Add(images.ShrinkPhoto(bytes)); }
                catch (InvalidImageException) { Error("photos", $"La foto {file.FileName} no se puede leer."); }
            }
        }

        byte[]? gif = null;
        if (form.Files.GetFile("gif") is { } gifFile)
        {
            if (gifFile.Length > MaxGifBytes) Error("gif", "El GIF supera 10 MB.");
            else
            {
                var bytes = await ReadAllAsync(gifFile);
                if (ImageProcessor.Detect(bytes) != ImageKind.Gif) Error("gif", "El archivo no es un GIF.");
                else
                {
                    try { images.EnsureReadable(bytes); gif = bytes; }
                    catch (InvalidImageException) { Error("gif", "El GIF no se puede leer."); }
                }
            }
        }

        if (errors.Count > 0) return (null, errors.ToDictionary(e => e.Key, e => e.Value.ToArray()));

        return (new ExerciseForm
        {
            Name = name,
            Description = description,
            Language = language,
            MainMuscleId = mainMuscleId!.Value,
            SecondaryMuscleIds = secondaryIds,
            EquipmentId = equipmentId!.Value,
            Level = level,
            Photos = photos,
            Gif = gif,
            RemoveMediaIds = form["removeMediaIds"].Select(ParseInt).OfType<int>().ToList(),
        }, []);
    }

    private static int? ParseInt(string? value) => int.TryParse(value, out var number) ? number : null;

    private static int? ParseInt(StringValues value) => ParseInt(value.ToString());

    private static async Task<byte[]> ReadAllAsync(IFormFile file)
    {
        using var stream = new MemoryStream((int)file.Length);
        await file.CopyToAsync(stream);
        return stream.ToArray();
    }
}
