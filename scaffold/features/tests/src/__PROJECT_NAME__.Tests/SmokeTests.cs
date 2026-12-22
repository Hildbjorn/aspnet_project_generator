using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace __ROOT_NAMESPACE__.Tests;

public sealed class SmokeTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Home_page_returns_ok()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("__SITE_NAME__", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Unknown_page_returns_not_found_page()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/no-such-page");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Страница не существует", await response.Content.ReadAsStringAsync());
    }
}
