using GymMarket.Api.Extensions;
using GymMarket.Api.Features.Auth;
using GymMarket.Application.Models;
using GymMarket.Application.UseCases.Exercises.Commands;
using GymMarket.Application.UseCases.Exercises.Commands.CreateExercise;
using GymMarket.Application.UseCases.Exercises.Commands.DeleteExercise;
using GymMarket.Application.UseCases.Exercises.Commands.UpdateExercise;
using Microsoft.AspNetCore.Http.Features;

namespace GymMarket.Api.Features.Exercises;

public static class ExerciseWriteEndpoints
{
    // Every photo and the GIF at their limits, plus 1 MiB for the text fields and multipart framing.
    public const long MaxRequestBytes =
        ExerciseLimits.MaxPhotos * ExerciseLimits.MaxPhotoBytes + ExerciseLimits.MaxGifBytes + 1024 * 1024;

    public static void MapExerciseWriteEndpoints(this IEndpointRouteBuilder app)
    {
        // Antiforgery is off: the admin cookie is SameSite=Strict, so other sites cannot send it.
        var group = app.MapGroup("/api/exercises")
            .RequireAuthorization(AuthEndpoints.AdminPolicy)
            .DisableAntiforgery();

        group.MapPost("", CreateAsync);
        group.MapPut("/{id:int}", UpdateAsync);
        group.MapDelete("/{id:int}", async (int id, IMediator mediator, CancellationToken cancellationToken) =>
            (await mediator.Send(new DeleteExerciseCommand(id), cancellationToken)).ToResults());
    }

    private static async Task<IResult> CreateAsync(HttpRequest request, IMediator mediator, CancellationToken cancellationToken)
    {
        var form = await ReadFormAsync(request);
        var command = await FillAsync(form, new CreateExerciseCommand());

        var result = await mediator.Send(command, cancellationToken);
        return result.IsSuccess
            ? Results.Created($"/api/exercises/{result.Value.Id}", result.Value)
            : result.ToResults();
    }

    private static async Task<IResult> UpdateAsync(int id, HttpRequest request, IMediator mediator, CancellationToken cancellationToken)
    {
        var form = await ReadFormAsync(request);
        var command = await FillAsync(form, new UpdateExerciseCommand
        {
            Id = id,
            RemoveMediaIds = form["removeMediaIds"].Select(ParseInt).OfType<int>().ToList(),
        });

        return (await mediator.Send(command, cancellationToken)).ToResults();
    }

    private static Task<IFormCollection> ReadFormAsync(HttpRequest request)
    {
        if (request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
            limit.MaxRequestBodySize = MaxRequestBytes;

        return request.ReadFormAsync();
    }

    private static async Task<TCommand> FillAsync<TCommand>(IFormCollection form, TCommand command)
        where TCommand : ExerciseCommand
    {
        var photos = new List<UploadedImage>();
        foreach (var file in form.Files.GetFiles("photos")) photos.Add(await ReadAsync(file));

        // `with` copies the concrete command, so the fields only the caller knows (the id) survive.
        ExerciseCommand fields = command;
        return (TCommand)(fields with
        {
            Name = form["name"].ToString(),
            Description = form["description"].ToString(),
            Language = form["language"].ToString(),
            MainMuscleId = ParseInt(form["mainMuscleId"].ToString()),
            SecondaryMuscleIds = form["secondaryMuscleIds"].Select(ParseInt).ToList(),
            EquipmentId = ParseInt(form["equipmentId"].ToString()),
            Level = form["level"].ToString(),
            Photos = photos,
            Gif = form.Files.GetFile("gif") is { } gif ? await ReadAsync(gif) : null,
        });
    }

    private static int? ParseInt(string? value) => int.TryParse(value, out var number) ? number : null;

    private static async Task<UploadedImage> ReadAsync(IFormFile file)
    {
        using var stream = new MemoryStream((int)file.Length);
        await file.CopyToAsync(stream);
        return new UploadedImage(file.FileName, stream.ToArray());
    }
}
