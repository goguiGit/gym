using GymMarket.Api.Data;
using GymMarket.Api.Features.Lookups;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<GymMarketDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("GymMarket")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<GymMarketDbContext>().Database.Migrate();
}

app.MapLookupEndpoints();

app.Run();

public partial class Program;
