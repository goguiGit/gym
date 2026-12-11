using System.Text.Json.Serialization;
using GymMarket.Api.Data;
using GymMarket.Api.Features.Exercises;
using GymMarket.Api.Features.Lookups;
using GymMarket.Api.Features.Media;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<GymMarketDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("GymMarket")));
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<GymMarketDbContext>().Database.Migrate();
}

app.MapLookupEndpoints();
app.MapExerciseQueryEndpoints();
app.MapMediaEndpoints();

app.Run();

public partial class Program;
