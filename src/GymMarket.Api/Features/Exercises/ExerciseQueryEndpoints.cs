using GymMarket.Api.Extensions;
using GymMarket.Application.UseCases.Exercises.Queries.GetExercise;
using GymMarket.Application.UseCases.Exercises.Queries.SearchExercises;

namespace GymMarket.Api.Features.Exercises;

public static class ExerciseQueryEndpoints
{
    public static void MapExerciseQueryEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/exercises", SearchAsync);
        app.MapGet("/api/exercises/{id:int}", async (int id, IMediator mediator, CancellationToken cancellationToken) =>
            (await mediator.Send(new GetExerciseQuery(id), cancellationToken)).ToResults());
    }

    private static async Task<IResult> SearchAsync(
        IMediator mediator, CancellationToken cancellationToken, string? q, int? muscleId, int? equipmentId, int page = 1) =>
        (await mediator.Send(new SearchExercisesQuery(q, muscleId, equipmentId, page), cancellationToken)).ToResults();
}
