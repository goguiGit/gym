using GymMarket.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GymMarket.Api.Features.Lookups;

public record LookupItem(int Id, string Name);

public static class LookupEndpoints
{
    public static void MapLookupEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/muscles", (GymMarketDbContext db) =>
            db.Muscles.OrderBy(m => m.Name).Select(m => new LookupItem(m.Id, m.Name)).ToListAsync());

        app.MapGet("/api/equipment", (GymMarketDbContext db) =>
            db.Equipment.OrderBy(e => e.Name).Select(e => new LookupItem(e.Id, e.Name)).ToListAsync());
    }
}
