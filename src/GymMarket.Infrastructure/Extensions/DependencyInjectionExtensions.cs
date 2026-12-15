using GymMarket.Application.Interfaces;
using GymMarket.Application.Interfaces.Repositories;
using GymMarket.Infrastructure.Repositories;
using GymMarket.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GymMarket.Infrastructure.Extensions;

public static class DependencyInjectionExtensions
{
    public const string ConnectionStringName = "GymMarket";

    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Read when the context is built, not here: tests replace the connection string after this runs.
        services.AddDbContext<GymMarketDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString(ConnectionStringName)));

        services.AddScoped<IExerciseRepository, ExerciseRepository>();
        services.AddScoped<IMuscleRepository, MuscleRepository>();
        services.AddScoped<IEquipmentRepository, EquipmentRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IImageProcessor, ImageProcessor>();
        services.AddHttpClient<IWgerClient, WgerClient>(http =>
        {
            http.BaseAddress = new Uri(WgerClient.BaseUrl);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("GymMarket-importer");
            http.MaxResponseContentBufferSize = 25 * 1024 * 1024;
            http.Timeout = TimeSpan.FromSeconds(60);
        });

        return services;
    }

    public static void MigrateDatabase(this IHost host)
    {
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<GymMarketDbContext>().Database.Migrate();
    }
}
