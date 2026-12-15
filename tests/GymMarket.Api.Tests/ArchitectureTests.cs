using GymMarket.Application.Interfaces.Repositories;
using MediatR;
using Shouldly;

namespace GymMarket.Api.Tests;

// The compiler drops references nothing uses, so these see what the code really depends on.
public class ArchitectureTests
{
    [Fact]
    public void Domain_depends_only_on_the_base_class_library() =>
        ReferencesOf(typeof(Exercise)).Where(name => !name.StartsWith("System.")).ShouldBeEmpty();

    [Fact]
    public void Application_knows_neither_the_database_nor_the_web()
    {
        string[] forbidden = ["GymMarket.Infrastructure", "GymMarket.Api", "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore"];

        ReferencesOf(typeof(IExerciseRepository)).Where(name => forbidden.Any(name.StartsWith)).ShouldBeEmpty();
    }

    [Fact]
    public void Api_reaches_the_database_only_through_Application() =>
        ReferencesOf(typeof(Program)).Where(name => name.StartsWith("Microsoft.EntityFrameworkCore")).ShouldBeEmpty();

    [Fact]
    public void Every_request_returns_a_Result()
    {
        var requests = typeof(IExerciseRepository).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(IBaseRequest).IsAssignableFrom(type))
            .ToList();

        requests.ShouldNotBeEmpty();
        requests.Where(type => !type.GetInterfaces().Any(ReturnsResult)).ShouldBeEmpty();
    }

    // ValidationBehavior only joins the pipeline of such a request: any other would skip its validators silently.
    private static bool ReturnsResult(Type contract) =>
        contract.IsGenericType
        && contract.GetGenericTypeDefinition() == typeof(IRequest<>)
        && typeof(Ardalis.Result.IResult).IsAssignableFrom(contract.GetGenericArguments()[0]);

    private static IEnumerable<string> ReferencesOf(Type type) =>
        type.Assembly.GetReferencedAssemblies().Select(reference => reference.Name!);
}
