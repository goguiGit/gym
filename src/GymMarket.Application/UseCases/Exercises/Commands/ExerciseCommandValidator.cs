using FluentValidation;
using GymMarket.Application.Exceptions;
using GymMarket.Application.Interfaces;
using GymMarket.Application.Services;

namespace GymMarket.Application.UseCases.Exercises.Commands;

public abstract class ExerciseCommandValidator<TCommand> : AbstractValidator<TCommand>
    where TCommand : ExerciseCommand
{
    private static readonly ImageKind[] PhotoKinds = [ImageKind.Jpeg, ImageKind.Png, ImageKind.WebP, ImageKind.Heic];

    protected ExerciseCommandValidator(IMuscleRepository muscles, IEquipmentRepository equipment, IImageProcessor images)
    {
        RuleFor(x => x.Name).Cascade(CascadeMode.Stop)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("El nombre es obligatorio.")
            .Must(name => name!.Trim().Length <= 200).WithMessage("El nombre no puede superar 200 caracteres.");

        RuleFor(x => x.Description)
            .Must(description => !string.IsNullOrWhiteSpace(description)).WithMessage("La descripción es obligatoria.");

        RuleFor(x => x.Language)
            .Must(language => language is "es" or "en").WithMessage("Idioma no válido.");

        RuleFor(x => x.MainMuscleId)
            .MustAsync(async (id, cancellationToken) => id is { } value && await muscles.ExistsAsync(value, cancellationToken))
            .WithMessage("Elige el músculo principal.");

        RuleFor(x => x.SecondaryMuscleIds)
            .MustAsync(async (command, ids, cancellationToken) =>
            {
                var wanted = command.SecondaryMuscleIdsWithoutMain();
                return !ids.Contains(null) && await muscles.CountAsync(wanted, cancellationToken) == wanted.Count;
            })
            .WithMessage("Hay músculos secundarios que no existen.");

        RuleFor(x => x.EquipmentId)
            .MustAsync(async (id, cancellationToken) => id is { } value && await equipment.ExistsAsync(value, cancellationToken))
            .WithMessage("Elige el equipamiento.");

        RuleFor(x => x.Level)
            .Must((command, level) => command.TryGetLevel(out _)).WithMessage("Nivel no válido.");

        RuleFor(x => x.Photos).Custom((photos, context) =>
        {
            if (photos.Count > ExerciseLimits.MaxPhotos)
            {
                context.AddFailure(ExerciseLimits.TooManyPhotos);
                return;
            }

            // shortcut: the handler shrinks every accepted photo a second time, hand the result over if uploads get slow.
            foreach (var photo in photos)
            {
                if (photo.Content.LongLength > ExerciseLimits.MaxPhotoBytes)
                    context.AddFailure($"La foto {photo.FileName} supera 20 MB.");
                else if (ImageSignature.Detect(photo.Content) is not { } kind || !PhotoKinds.Contains(kind))
                    context.AddFailure($"La foto {photo.FileName} no es JPEG, PNG, WebP ni HEIC.");
                else if (!Decodes(() => images.ShrinkPhoto(photo.Content)))
                    context.AddFailure($"La foto {photo.FileName} no se puede leer.");
            }
        });

        RuleFor(x => x.Gif).Custom((gif, context) =>
        {
            if (gif is null) return;

            if (gif.Content.LongLength > ExerciseLimits.MaxGifBytes) context.AddFailure("El GIF supera 10 MB.");
            else if (ImageSignature.Detect(gif.Content) != ImageKind.Gif) context.AddFailure("El archivo no es un GIF.");
            else if (!Decodes(() => images.EnsureReadable(gif.Content))) context.AddFailure("El GIF no se puede leer.");
        });
    }

    private static bool Decodes(Action decode)
    {
        try
        {
            decode();
            return true;
        }
        catch (InvalidImageException)
        {
            return false;
        }
    }
}
