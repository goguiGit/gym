using System.Text.Json.Serialization;
using GymMarket.Api.Data;
using GymMarket.Api.Features.Auth;
using GymMarket.Api.Features.Exercises;
using GymMarket.Api.Features.Lookups;
using GymMarket.Api.Features.Media;
using GymMarket.Api.Import.Wger;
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
builder.Services.AddHttpClient<WgerClient>(http =>
{
    http.BaseAddress = new Uri(WgerClient.BaseUrl);
    http.DefaultRequestHeaders.UserAgent.ParseAdd("GymMarket-importer");
    http.MaxResponseContentBufferSize = 25 * 1024 * 1024;
    http.Timeout = TimeSpan.FromSeconds(60);
});
builder.Services.AddScoped<WgerImporter>();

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

if (args is ["import-wger"])
{
    using var scope = app.Services.CreateScope();
    try
    {
        var summary = await scope.ServiceProvider.GetRequiredService<WgerImporter>().ImportAsync(CancellationToken.None);
        Console.WriteLine($"Importados: {summary.Imported} · Ya existían: {summary.AlreadyThere} · " +
            $"Sin texto en español ni inglés: {summary.NoSpanishOrEnglish} · Imágenes omitidas: {summary.ImagesSkipped}");
    }
    catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or TaskCanceledException)
    {
        Console.Error.WriteLine($"Error al leer wger: {ex.Message}. Lo importado se conserva; vuelve a ejecutar para continuar.");
        Environment.ExitCode = 1;
    }
    return;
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
