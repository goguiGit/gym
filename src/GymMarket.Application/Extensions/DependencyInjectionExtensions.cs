using FluentValidation;
using GymMarket.Application.Behaviors;
using GymMarket.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GymMarket.Application.Extensions;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjectionExtensions).Assembly;

        services.AddMediatR(x =>
        {
            x.RegisterServicesFromAssembly(assembly);
            x.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        services.AddValidatorsFromAssembly(assembly);
        services.AddSingleton<ThumbnailUpdater>();

        return services;
    }
}
