using GymMarket.Application.UseCases.Exercises.Queries.ExerciseMediaExists;
using GymMarket.Application.UseCases.Exercises.Queries.GetExerciseMedia;

namespace GymMarket.Api.Features.Media;

public static class MediaEndpoints
{
    public static void MapMediaEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/media/{id:int}", async (int id, HttpContext http, IMediator mediator, CancellationToken cancellationToken) =>
        {
            // Media is immutable (an edit creates a new row), so the id is a valid ETag.
            var etag = $"\"{id}\"";

            if (http.Request.Headers.IfNoneMatch == etag)
            {
                var exists = await mediator.Send(new ExerciseMediaExistsQuery(id), cancellationToken);
                return exists.IsSuccess ? Results.StatusCode(304) : Results.NotFound();
            }

            var media = await mediator.Send(new GetExerciseMediaQuery(id), cancellationToken);
            if (!media.IsSuccess) return Results.NotFound();

            http.Response.Headers.ETag = etag;
            http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            return Results.Bytes(media.Value.Content, media.Value.ContentType);
        });
    }
}
