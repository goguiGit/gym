using GymMarket.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GymMarket.Api.Features.Media;

public static class MediaEndpoints
{
    public static void MapMediaEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/media/{id:int}", async (int id, HttpContext http, GymMarketDbContext db) =>
        {
            // Media is immutable (an edit creates a new row), so the id is a valid ETag.
            var etag = $"\"{id}\"";

            if (http.Request.Headers.IfNoneMatch == etag)
                return await db.ExerciseMedia.AnyAsync(m => m.Id == id) ? Results.StatusCode(304) : Results.NotFound();

            var media = await db.ExerciseMedia
                .Where(m => m.Id == id)
                .Select(m => new { m.ContentType, m.Content })
                .SingleOrDefaultAsync();
            if (media is null) return Results.NotFound();

            http.Response.Headers.ETag = etag;
            http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            return Results.Bytes(media.Content, media.ContentType);
        });
    }
}
