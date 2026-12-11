using System.Net.Http.Json;
using GymMarket.Api.Features.Lookups;
using Shouldly;

namespace GymMarket.Api.Tests;

[Collection("api")]
public class LookupEndpointsTests(ApiFactory factory)
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task Muscles_are_the_seeded_spanish_list_sorted_by_name()
    {
        var muscles = await client.GetFromJsonAsync<List<LookupItem>>("/api/muscles");

        muscles!.Count.ShouldBe(15);
        muscles[0].Name.ShouldBe("Bíceps");
        muscles[^1].Name.ShouldBe("Tríceps");
        muscles.ShouldContain(m => m.Id == 10 && m.Name == "Cuádriceps");
    }

    [Fact]
    public async Task Equipment_includes_bodyweight()
    {
        var equipment = await client.GetFromJsonAsync<List<LookupItem>>("/api/equipment");

        equipment!.Count.ShouldBe(12);
        equipment.ShouldContain(e => e.Id == 7 && e.Name == "Peso corporal");
    }
}
