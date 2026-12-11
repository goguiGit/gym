using GymMarket.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GymMarket.Api.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=GymMarket_Tests;Trusted_Connection=True;TrustServerCertificate=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:GymMarket", ConnectionString);
    }

    public Task InitializeAsync() => WithDbAsync(async db =>
    {
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
        return true;
    });

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    public Task ResetAsync() => WithDbAsync(db => db.Exercises.ExecuteDeleteAsync());

    public async Task<T> WithDbAsync<T>(Func<GymMarketDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<GymMarketDbContext>());
    }
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFactory>;
