using GymMarket.Api.Extensions;
using GymMarket.Api.Features.Auth;
using GymMarket.Application.Models;
using GymMarket.Application.UseCases.Exercises.Commands;
using GymMarket.Application.UseCases.Exercises.Commands.CreateExercise;
using GymMarket.Application.UseCases.Exercises.Commands.DeleteExercise;
using GymMarket.Application.UseCases.Exercises.Commands.UpdateExercise;
using GymMarket.Application.UseCases.Exercises.Queries.GetExercise;
using Microsoft.AspNetCore.Http.Features;

namespace GymMarket.Api.Features.Exercises;

// No endpoint here passes the request-aborted token on: once the body is read,
// a write runs to completion even if the client has gone away.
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
        group.MapDelete("/{id:int}", async (int id, IMediator mediator) =>
            (await mediator.Send(new DeleteExerciseCommand(id))).ToResults());
    }

    private static async Task<IResult> CreateAsync(HttpRequest request, IMediator mediator)
    {
        var command = await FillAsync(await ReadFormAsync(request), new CreateExerciseCommand());

        var result = await mediator.Send(command);
        return result.IsSuccess
            ? Results.Created($"/api/exercises/{result.Value.Id}", result.Value)
            : result.ToResults();
    }

    private static async Task<IResult> UpdateAsync(int id, HttpRequest request, IMediator mediator)
    {
        // Answered before the body is read: an upload for an exercise that does not exist is never read or validated.
        if (!(await mediator.Send(new GetExerciseQuery(id))).IsSuccess) return Results.NotFound();

        var form = await ReadFormAsync(request);
        var command = await FillAsync(form, new UpdateExerciseCommand
        {
            Id = id,
            RemoveMediaIds = form["removeMediaIds"].Select(ParseInt).OfType<int>().ToList(),
        });

        return (await mediator.Send(command)).ToResults();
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
        // One photo and one byte over the limits is all the validator needs to reject an upload.
        // shortcut: a request's uploads are all held in memory (at most MaxRequestBytes), stream them if that hurts.
        var photos = new List<UploadedImage>();
        foreach (var file in form.Files.GetFiles("photos").Take(ExerciseLimits.MaxPhotos + 1))
            photos.Add(await ReadAsync(file, ExerciseLimits.MaxPhotoBytes));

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
            Gif = form.Files.GetFile("gif") is { } gif ? await ReadAsync(gif, ExerciseLimits.MaxGifBytes) : null,
        });
    }

    private static int? ParseInt(string? value) => int.TryParse(value, out var number) ? number : null;

    private static async Task<UploadedImage> ReadAsync(IFormFile file, long maxBytes)
    {
        var content = new byte[Math.Min(file.Length, maxBytes + 1)];
        await using var stream = file.OpenReadStream();
        await stream.ReadExactlyAsync(content);
        return new UploadedImage(file.FileName, content);
    }
}
