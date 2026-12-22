using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Apg.IntegrationTests.Support;

/// <summary>
/// Запущенный сгенерированный сайт: старт на свободном порту, ожидание готовности,
/// накопление логов и остановка дерева процессов.
/// </summary>
internal sealed class GeneratedSite : IDisposable
{
    private readonly StringBuilder _log = new();
    private readonly object _gate = new();
    private readonly Process _process;

    private GeneratedSite(Process process, string baseUrl)
    {
        _process = process;
        BaseUrl = baseUrl;
    }

    public string BaseUrl { get; }

    public string Log
    {
        get
        {
            lock (_gate)
            {
                return _log.ToString();
            }
        }
    }

    public static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    public static GeneratedSite Start(string workingDirectory, string projectRelativePath)
    {
        var port = GetFreePort();
        var url = $"http://127.0.0.1:{port}";

        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        foreach (var argument in new[]
                 {
                     "run", "--project", projectRelativePath, "--no-build", "--no-launch-profile",
                 })
        {
            startInfo.ArgumentList.Add(argument);
        }

        startInfo.Environment["ASPNETCORE_URLS"] = url;
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        startInfo.Environment["DOTNET_NOLOGO"] = "1";

        var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Не удалось запустить сгенерированный проект.");

        var site = new GeneratedSite(process, url);
        process.OutputDataReceived += (_, args) => site.Append("out", args.Data);
        process.ErrorDataReceived += (_, args) => site.Append("err", args.Data);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return site;
    }

    public async Task<(HttpStatusCode Status, string Body)> WaitForHomeAsync(
        TimeSpan? timeout = null)
    {
        var limit = timeout ?? TimeSpan.FromSeconds(60);
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var deadline = DateTime.UtcNow + limit;

        while (DateTime.UtcNow < deadline)
        {
            if (_process.HasExited)
            {
                break;
            }

            try
            {
                using var response = await client.GetAsync(BaseUrl + "/");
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
            $"Сайт не ответил за {limit.TotalSeconds:0} с: {BaseUrl}{Environment.NewLine}{Log}");
    }

    public void Dispose()
    {
        try
        {
            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
                _process.WaitForExit(5000);
            }
        }
        catch (InvalidOperationException)
        {
        }

        _process.Dispose();
    }

    private void Append(string stream, string? line)
    {
        if (line is null)
        {
            return;
        }

        lock (_gate)
        {
            _log.Append('[').Append(stream).Append("] ").AppendLine(line);
        }
    }
}
