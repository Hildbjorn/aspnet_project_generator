using System.Diagnostics;

namespace Apg.IntegrationTests;

/// <summary>
/// Запускает собранный инструмент как отдельный процесс: проверяет реальные
/// коды возврата и то, что scaffold.zip встроен в сборку.
/// </summary>
public class ToolProcessTests
{
    [Fact]
    public async Task Version_runs_as_process()
    {
        var result = await RunToolAsync("--version");

        Assert.Equal(0, result.Code);
        Assert.StartsWith("apg ", result.StdOut);
    }

    [Fact]
    public async Task Self_test_runs_as_process()
    {
        var result = await RunToolAsync("--self-test");

        Assert.True(result.Code == 0, $"stdout: {result.StdOut}{Environment.NewLine}stderr: {result.StdErr}");
        Assert.Contains("OK", result.StdOut);
    }

    private static async Task<(int Code, string StdOut, string StdErr)> RunToolAsync(params string[] args)
    {
        var repoRoot = FindRepoRoot();
        var project = Path.Combine(repoRoot, "src", "Apg", "Apg.csproj");

        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = repoRoot,
        };
        startInfo.ArgumentList.Add("run");
        startInfo.ArgumentList.Add("--project");
        startInfo.ArgumentList.Add(project);
        startInfo.ArgumentList.Add("--no-build");
        startInfo.ArgumentList.Add("--");
        foreach (var arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Не удалось запустить dotnet run.");

        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        await process.WaitForExitAsync(timeout.Token);

        return (process.ExitCode, await stdoutTask, await stderrTask);
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Directory.Build.props"))
                && Directory.Exists(Path.Combine(directory.FullName, "scaffold")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Корень репозитория не найден.");
    }
}
