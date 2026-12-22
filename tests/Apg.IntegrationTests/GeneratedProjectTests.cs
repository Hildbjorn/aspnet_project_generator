using System.Net;

using Apg.IntegrationTests.Support;

namespace Apg.IntegrationTests;

/// <summary>
/// Сквозной сценарий фазы 2: генерация, сборка, запуск сгенерированного сайта
/// и проверка главной страницы.
/// </summary>
[Collection("Generated projects")]
public class GeneratedProjectTests
{
    [Theory]
    [InlineData("plain", null, false)]
    [InlineData("minimal", "custom", true)]
    [InlineData("minimal", "identity", true)]
    public async Task Generated_project_builds_and_serves_home(
        string preset,
        string? auth,
        bool expectCaptcha)
    {
        using var temp = new TempDirectory();
        var name = "IntegrationShop";
        var target = Path.Combine(temp.Path, preset + "-" + (auth ?? "none"));

        var toolArgs = new List<string>
        {
            "--preset", preset,
            "--name", name,
            "--target", target,
            "--no-runserver",
            "--no-admin",
            "--yes",
        };
        if (auth is not null)
        {
            toolArgs.Add("--auth");
            toolArgs.Add(auth);
        }

        var tool = await ToolRunner.RunAsync(TimeSpan.FromMinutes(5), [.. toolArgs]);

        Assert.True(
            tool.Code == 0,
            $"apg вернул {tool.Code}.{Environment.NewLine}stdout: {tool.StdOut}{Environment.NewLine}stderr: {tool.StdErr}");
        Assert.True(File.Exists(Path.Combine(target, name + ".sln")), "не создано решение .sln");
        Assert.True(
            File.Exists(Path.Combine(target, "src", name, name + ".csproj")),
            "не создан проект приложения");

        using var site = GeneratedSite.Start(target, Path.Combine("src", name));
        var (status, body) = await site.WaitForHomeAsync();

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Integration", body);

        if (expectCaptcha)
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            using var captcha = await client.GetAsync($"{site.BaseUrl}/captcha-image");
            Assert.Equal(HttpStatusCode.OK, captcha.StatusCode);
            Assert.Equal("image/png", captcha.Content.Headers.ContentType?.MediaType);

            using var missing = await client.GetAsync($"{site.BaseUrl}/no-such-page");
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            Assert.Contains("Страница не существует", await missing.Content.ReadAsStringAsync());
        }
    }
}

[CollectionDefinition("Generated projects", DisableParallelization = true)]
public class GeneratedProjectsCollection;
