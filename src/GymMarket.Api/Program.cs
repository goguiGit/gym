using System.Text.Json.Serialization;
using GymMarket.Api.Data;
using GymMarket.Api.Features.Auth;
using GymMarket.Api.Features.Exercises;
using GymMarket.Api.Features.Lookups;
using GymMarket.Api.Features.Media;
using GymMarket.Api.Media;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

if (args is ["hash-password", var password])
{
    Console.WriteLine(AuthEndpoints.HashPassword(password));
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<GymMarketDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("GymMarket")));
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddSingleton<ImageProcessor>();
builder.Services.AddSingleton<ThumbnailUpdater>();

builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection("Admin"));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "gm_admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        // An API answers with status codes, not redirects to a login page.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AuthEndpoints.AdminPolicy, policy => policy.RequireAuthenticatedUser());

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<GymMarketDbContext>().Database.Migrate();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapLookupEndpoints();
app.MapExerciseQueryEndpoints();
app.MapExerciseWriteEndpoints();
app.MapMediaEndpoints();

app.Run();

public partial class Program;
