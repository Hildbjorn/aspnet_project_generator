using System.Diagnostics;

namespace Apg.IntegrationTests.Support;

internal static class ToolRunner
{
    public static Task<(int Code, string StdOut, string StdErr)> RunAsync(
        TimeSpan timeout,
        string[] args) =>
        RunAsync(timeout, args, environment: null);

    public static async Task<(int Code, string StdOut, string StdErr)> RunAsync(
        TimeSpan timeout,
        string[] args,
        IReadOnlyDictionary<string, string?>? environment)
    {
        var repoRoot = FindRepoRoot();
        var project = Path.Combine(repoRoot, "src", "Apg", "Apg.csproj");

        var runArgs = new List<string> { "run", "--project", project, "--no-build", "--" };
        runArgs.AddRange(args);

        return await RunDotnetAsync(repoRoot, runArgs, timeout, environment);
    }

    /// <summary>Запускает сгенерированное приложение (<c>dotnet run --no-build -- ...</c>).</summary>
    public static async Task<(int Code, string StdOut, string StdErr)> RunGeneratedAppAsync(
        string workingDirectory,
        string projectRelativePath,
        TimeSpan timeout,
        IReadOnlyDictionary<string, string?>? environment = null,
        params string[] appArgs)
    {
        var runArgs = new List<string>
        {
            "run", "--project", projectRelativePath, "--no-build", "--no-launch-profile", "--",
        };
        runArgs.AddRange(appArgs);

        return await RunDotnetAsync(workingDirectory, runArgs, timeout, environment);
    }

    public static Task<(int Code, string StdOut, string StdErr)> RunDotnetAsync(
        string workingDirectory,
        IReadOnlyList<string> args,
        TimeSpan timeout,
        IReadOnlyDictionary<string, string?>? environment = null) =>
        RunProcessAsync("dotnet", args, workingDirectory, timeout, environment);

    /// <summary>Запускает произвольный процесс (например, установленный <c>apg</c>) без shell.</summary>
    public static async Task<(int Code, string StdOut, string StdErr)> RunProcessAsync(
        string fileName,
        IReadOnlyList<string> args,
        string workingDirectory,
        TimeSpan timeout,
        IReadOnlyDictionary<string, string?>? environment = null)
    {
        var startInfo = new ProcessStartInfo(fileName)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = workingDirectory,
        };

        foreach (var arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        startInfo.Environment["DOTNET_NOLOGO"] = "1";

        if (environment is not null)
        {
            foreach (var (key, value) in environment)
            {
                if (value is null)
                {
                    startInfo.Environment.Remove(key);
                }
                else
                {
                    startInfo.Environment[key] = value;
                }
            }
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Не удалось запустить {fileName}.");

        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();

        using var cancellation = new CancellationTokenSource(timeout);
        await process.WaitForExitAsync(cancellation.Token);

        return (process.ExitCode, await stdoutTask, await stderrTask);
    }

    public static string FindRepoRoot()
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
