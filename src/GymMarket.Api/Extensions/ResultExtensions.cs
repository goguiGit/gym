using System.Text.Json;
using Ardalis.Result;

namespace GymMarket.Api.Extensions;

public static class ResultExtensions
{
    public static Microsoft.AspNetCore.Http.IResult ToResults<T>(this Result<T> result) => result.Status switch
    {
        ResultStatus.Ok => Results.Ok(result.Value),
        ResultStatus.NoContent => Results.NoContent(),
        ResultStatus.NotFound => Results.NotFound(),
        // Validators name errors after command properties ("MainMuscleId"); clients read the JSON name of the field.
        ResultStatus.Invalid => Results.ValidationProblem(result.ValidationErrors
            .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.Identifier))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),
        _ => throw new InvalidOperationException($"No HTTP response is mapped for {result.Status}."),
    };
}
