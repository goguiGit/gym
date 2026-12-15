using GymMarket.Api.Extensions;
using GymMarket.Application.UseCases.Lookups.Queries.GetEquipment;
using GymMarket.Application.UseCases.Lookups.Queries.GetMuscles;

namespace GymMarket.Api.Features.Lookups;

public static class LookupEndpoints
{
    public static void MapLookupEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/muscles", async (IMediator mediator, CancellationToken cancellationToken) =>
            (await mediator.Send(new GetMusclesQuery(), cancellationToken)).ToResults());

        app.MapGet("/api/equipment", async (IMediator mediator, CancellationToken cancellationToken) =>
            (await mediator.Send(new GetEquipmentQuery(), cancellationToken)).ToResults());
    }
}
