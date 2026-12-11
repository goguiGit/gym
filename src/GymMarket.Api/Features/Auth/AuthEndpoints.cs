using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GymMarket.Api.Features.Auth;

public record LoginRequest(string? UserName, string? Password);

public static class AuthEndpoints
{
    public const string AdminPolicy = "Admin";

    private static readonly PasswordHasher<string> Hasher = new();

    public static string HashPassword(string password) => Hasher.HashPassword(string.Empty, password);

    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth");

        auth.MapPost("/login", async (LoginRequest request, IOptions<AdminOptions> options, HttpContext http) =>
        {
            var admin = options.Value;
            if (!IsValid(admin, request)) return Results.Unauthorized();

            var identity = new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, admin.UserName!)], CookieAuthenticationDefaults.AuthenticationScheme);
            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
            return Results.NoContent();
        });

        auth.MapPost("/logout", async (HttpContext http) =>
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        });

        auth.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new { userName = user.Identity!.Name }))
            .RequireAuthorization(AdminPolicy);
    }

    private static bool IsValid(AdminOptions admin, LoginRequest request)
    {
        if (string.IsNullOrEmpty(admin.UserName) || string.IsNullOrEmpty(admin.PasswordHash)) return false;
        if (request.UserName is null || request.Password is null) return false;
        if (!string.Equals(admin.UserName, request.UserName, StringComparison.Ordinal)) return false;

        return Hasher.VerifyHashedPassword(string.Empty, admin.PasswordHash, request.Password)
            != PasswordVerificationResult.Failed;
    }
}
