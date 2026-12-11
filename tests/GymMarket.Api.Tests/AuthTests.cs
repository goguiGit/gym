using System.Net;
using System.Net.Http.Json;
using Shouldly;

namespace GymMarket.Api.Tests;

[Collection("api")]
public class AuthTests(ApiFactory factory)
{
    private record MeResponse(string UserName);

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { userName = ApiFactory.AdminUser, password });

    [Fact]
    public async Task Login_with_right_credentials_then_me_returns_user()
    {
        var client = factory.CreateClient();

        (await LoginAsync(client, ApiFactory.AdminPassword)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var me = await client.GetFromJsonAsync<MeResponse>("/api/auth/me");
        me!.UserName.ShouldBe(ApiFactory.AdminUser);
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401()
    {
        var response = await LoginAsync(factory.CreateClient(), "wrong-password");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_without_cookie_returns_401_not_redirect()
    {
        var response = await factory.CreateClient().GetAsync("/api/auth/me");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_ends_the_session()
    {
        var client = await factory.CreateAdminClientAsync();

        (await client.PostAsync("/api/auth/logout", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await client.GetAsync("/api/auth/me")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
