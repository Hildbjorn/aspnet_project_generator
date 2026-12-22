using System.Diagnostics;
using System.Net;

using Apg.Model;

namespace Apg.Generation;

/// <summary>
/// Запускает <c>dotnet watch run</c>, ждёт готовности сайта и открывает браузер.
/// Ctrl+C останавливает дерево процессов.
/// </summary>
public sealed class DevServerLauncher(TextWriter output, TextWriter error)
{
    private static readonly TimeSpan ReadyTimeout = TimeSpan.FromSeconds(30);

    public async Task<int> RunAsync(
        ComposedProject project,
        GenerationOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(options);

        var url = $"http://127.0.0.1:{options.Port}";
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = project.TargetDirectory,
            UseShellExecute = false,
        };

        foreach (var argument in new[]
                 {
                     "watch", "run",
                     "--project", project.ProjectFileRelativePath,
                     "--no-hot-reload",
                     // launchSettings.json содержит свой applicationUrl; порт задаёт инструмент.
                     "--no-launch-profile",
                     "--",
                     "--urls", url,
                 })
        {
            startInfo.ArgumentList.Add(argument);
        }

        startInfo.Environment["ASPNETCORE_URLS"] = url;
        startInfo.Environment["DOTNET_WATCH_SUPPRESS_EMOJIS"] = "1";
        startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        startInfo.Environment["DOTNET_NOLOGO"] = "1";

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler handler = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };

        Console.CancelKeyPress += handler;
        try
        {
            var ready = await WaitForReadyAsync(url, process, cancellation.Token);
            if (!ready)
            {
                if (!process.HasExited)
                {
                    error.WriteLine(
                        $"Сервер не ответил за {ReadyTimeout.TotalSeconds:0} с: {url}. " +
                        "Проверьте вывод dotnet watch выше: обычно это занятый порт или ошибка сборки.");
                }

                return 1;
            }

            output.WriteLine();
            output.WriteLine($"Сайт запущен: {url}");
            output.WriteLine("Нажмите Ctrl+C, чтобы остановить сервер.");

            if (options.OpenBrowser)
            {
                OpenBrowser(url);
            }

            await WaitForStopAsync(process, cancellation.Token);
            return 0;
        }
        finally
        {
            Console.CancelKeyPress -= handler;
            Kill(process);
        }
    }

    private static async Task<bool> WaitForReadyAsync(
        string url,
        Process process,
        CancellationToken cancellationToken)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        var deadline = DateTime.UtcNow + ReadyTimeout;

        while (DateTime.UtcNow < deadline && !cancellationToken.IsCancellationRequested)
        {
            if (process.HasExited)
            {
                return false;
            }

            try
            {
                using var response = await client.GetAsync(url, cancellationToken);
                if (response.StatusCode is HttpStatusCode.OK
                    or HttpStatusCode.Redirect
                    or HttpStatusCode.Found
                    or HttpStatusCode.SeeOther)
                {
                    return true;
                }
            }
            catch (HttpRequestException)
            {
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
            }

            await Task.Delay(500, cancellationToken);
        }

        return false;
    }

    private static async Task WaitForStopAsync(Process process, CancellationToken cancellationToken)
    {
        var exitTask = process.WaitForExitAsync(CancellationToken.None);
        var cancelTask = Task.Delay(Timeout.Infinite, cancellationToken);
        await Task.WhenAny(exitTask, cancelTask);
    }

    private void OpenBrowser(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            error.WriteLine($"Не удалось открыть браузер: {exception.Message}");
        }
    }

    private static void Kill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
        }
        catch (NotSupportedException)
        {
        }
    }
}
