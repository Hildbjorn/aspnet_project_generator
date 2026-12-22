using System.Net;

using Microsoft.AspNetCore.Mvc.Testing;

using __ROOT_NAMESPACE__.Data;

namespace __ROOT_NAMESPACE__.Tests;

/// <summary>
/// API не должно уводить на HTML-логин: для <c>/api/*</c> отвечаем 401.
/// Тесты появляются только вместе с фичей <c>api</c>.
/// </summary>
public sealed class ApiTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
// # feature:api
    [Fact]
    public async Task Health_is_anonymous()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"status\":\"ok\"", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Me_returns_unauthorized_without_cookie()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_returns_current_user_after_login()
    {
        var user = await factory.CreateUserAsync(
            "api-user",
            "api-user@example.com",
            "Test1234!");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        using var login = await TestHttp.SubmitAsync(
            client,
            "/account/login",
// # feature:auth_identity
            ("Input.UserName", user.UserName!),
// # /feature:auth_identity
// # feature:auth_custom
            ("Input.Email", user.Email!),
// # /feature:auth_custom
            ("Input.Password", "Test1234!"));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        using var response = await client.GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(user.Email!, await response.Content.ReadAsStringAsync());
    }
// # /feature:api
}
