using System.Net;

using Apg.IntegrationTests.Support;

namespace Apg.IntegrationTests;

/// <summary>
/// Сквозной сценарий фазы 5: пресет <c>full</c> — API, графики, собственные тесты
/// и README с разделами по включённым фичам.
/// </summary>
[Collection("Generated projects")]
public class FullPresetTests
{
    [Fact]
    public async Task Full_preset_serves_api_and_charts_and_tests_pass()
    {
        using var temp = new TempDirectory();
        const string name = "FullShop";
        var target = Path.Combine(temp.Path, "full");

        var tool = await ToolRunner.RunAsync(
            TimeSpan.FromMinutes(5),
            [
                "--preset", "full",
                "--auth", "custom",
                "--name", name,
                "--target", target,
                "--no-admin",
                "--no-runserver",
                "--yes",
            ]);

        Assert.True(
            tool.Code == 0,
            $"apg вернул {tool.Code}.{Environment.NewLine}stdout: {tool.StdOut}{Environment.NewLine}stderr: {tool.StdErr}");

        var readme = await File.ReadAllTextAsync(Path.Combine(target, "README.md"));

        foreach (var section in new[] { "## API", "## Графики", "## Тесты", "## Форматирование" })
        {
            Assert.Contains(section, readme);
        }

        using (var site = GeneratedSite.Start(target, Path.Combine("src", name)))
        {
            var (status, body) = await site.WaitForHomeAsync();

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Contains("chartjs-speed", body);

            using var handler = new HttpClientHandler { AllowAutoRedirect = false };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };

            using var health = await client.GetAsync(site.BaseUrl + "/api/health");
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);

            using var me = await client.GetAsync(site.BaseUrl + "/api/me");
            Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);

            foreach (var asset in new[]
                     {
                         "/js/chartjs-init.js",
                         "/lib/chartjs/chart.umd.min.js",
                         "/css/chartjs.css",
                     })
            {
                using var response = await client.GetAsync(site.BaseUrl + asset);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            }
        }

        var tests = await ToolRunner.RunDotnetAsync(
            target,
            ["test", name + ".sln", "--no-build", "--nologo"],
            TimeSpan.FromMinutes(5));

        Assert.True(
            tests.Code == 0,
            $"тесты сгенерированного проекта упали.{Environment.NewLine}stdout: {tests.StdOut}{Environment.NewLine}stderr: {tests.StdErr}");

        // Фича format: стиль и пробелы уже выровнены генератором.
        var format = await ToolRunner.RunDotnetAsync(
            target,
            ["format", name + ".sln", "whitespace", "--verify-no-changes", "--no-restore"],
            TimeSpan.FromMinutes(5));

        Assert.True(
            format.Code == 0,
            $"dotnet format нашёл расхождения.{Environment.NewLine}stdout: {format.StdOut}{Environment.NewLine}stderr: {format.StdErr}");
    }
}
