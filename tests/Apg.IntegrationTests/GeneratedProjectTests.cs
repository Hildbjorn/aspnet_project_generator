using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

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

        var port = GetFreePort();
        var baseUrl = $"http://127.0.0.1:{port}";

        using var app = StartApp(target, name, baseUrl);
        using var logs = new LogBuffer(app);
        try
        {
            var (status, body) = await WaitForHomeAsync(baseUrl, app, logs);

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Contains("Integration", body);

            if (expectCaptcha)
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
                using var captcha = await client.GetAsync($"{baseUrl}/captcha-image");
                Assert.Equal(HttpStatusCode.OK, captcha.StatusCode);
                Assert.Equal("image/png", captcha.Content.Headers.ContentType?.MediaType);

                using var missing = await client.GetAsync($"{baseUrl}/no-such-page");
                Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
                Assert.Contains("Страница не существует", await missing.Content.ReadAsStringAsync());
            }
        }
        catch
        {
            // Логи приложения помогают понять причину падения сборки/запуска.
            Console.WriteLine(logs);
            throw;
        }
        finally
        {
            Kill(app);
        }
    }

    private static Process StartApp(string workingDirectory, string name, string url)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in new[]
                 {
                     "run",
                     "--project", Path.Combine("src", name),
                     "--no-build",
                     "--no-launch-profile",
                 })
        {
            startInfo.ArgumentList.Add(argument);
        }

        startInfo.Environment["ASPNETCORE_URLS"] = url;
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        startInfo.Environment["DOTNET_NOLOGO"] = "1";

        return Process.Start(startInfo)
            ?? throw new InvalidOperationException("Не удалось запустить сгенерированный проект.");
    }

    private static async Task<(HttpStatusCode Status, string Body)> WaitForHomeAsync(
        string baseUrl,
        Process process,
        LogBuffer logs)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(60);

        while (DateTime.UtcNow < deadline)
        {
            if (process.HasExited)
            {
                break;
            }

            try
            {
                using var response = await client.GetAsync(baseUrl + "/");
                if (response.IsSuccessStatusCode)
                {
                    return (response.StatusCode, await response.Content.ReadAsStringAsync());
                }
            }
            catch (HttpRequestException)
            {
            }
            catch (TaskCanceledException)
            {
            }

            await Task.Delay(500);
        }

        throw new InvalidOperationException(
            $"Сайт не ответил за 60 с: {baseUrl}{Environment.NewLine}{logs}");
    }

    private static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static void Kill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(5000);
            }
        }
        catch (InvalidOperationException)
        {
        }
    }

    private sealed class LogBuffer : IDisposable
    {
        private readonly StringBuilder _text = new();
        private readonly object _gate = new();

        public LogBuffer(Process process)
        {
            process.OutputDataReceived += (_, args) => Append("out", args.Data);
            process.ErrorDataReceived += (_, args) => Append("err", args.Data);
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }

        private void Append(string stream, string? line)
        {
            if (line is null)
            {
                return;
            }

            lock (_gate)
            {
                _text.Append('[').Append(stream).Append("] ").AppendLine(line);
            }
        }

        public override string ToString()
        {
            lock (_gate)
            {
                return _text.ToString();
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                _text.Clear();
            }
        }
    }
}

[CollectionDefinition("Generated projects", DisableParallelization = true)]
public class GeneratedProjectsCollection;
