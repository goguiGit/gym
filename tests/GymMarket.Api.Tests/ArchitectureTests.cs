using GymMarket.Application.Interfaces.Repositories;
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

    private static IEnumerable<string> ReferencesOf(Type type) =>
        type.Assembly.GetReferencedAssemblies().Select(reference => reference.Name!);
}
