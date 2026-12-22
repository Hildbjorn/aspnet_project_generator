using System.ComponentModel;
using System.Diagnostics;

namespace Apg.Cli;

public interface ISdkProbe
{
    IReadOnlyList<int> GetInstalledMajors();
}

/// <summary>Определяет установленные major-версии SDK через <c>dotnet --list-sdks</c>.</summary>
public sealed class DotnetSdkProbe : ISdkProbe
{
    private readonly string _dotnet;

    public DotnetSdkProbe(string? dotnetPath = null)
    {
        _dotnet = string.IsNullOrWhiteSpace(dotnetPath) ? "dotnet" : dotnetPath;
    }

    public IReadOnlyList<int> GetInstalledMajors()
    {
        try
        {
            var startInfo = new ProcessStartInfo(_dotnet)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            startInfo.ArgumentList.Add("--list-sdks");

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return [];
            }

            var stdoutTask = process.StandardOutput.ReadToEndAsync();
            process.WaitForExit(15_000);
            return Parse(stdoutTask.GetAwaiter().GetResult());
        }
        catch (Win32Exception)
        {
            return [];
        }
        catch (InvalidOperationException)
        {
            return [];
        }
    }

    /// <summary>Парсит вывод <c>dotnet --list-sdks</c>: «10.0.405 [C:\Program Files\dotnet\sdk]».</summary>
    public static IReadOnlyList<int> Parse(string output)
    {
        var majors = new SortedSet<int>();

        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var bracket = line.IndexOf('[', StringComparison.Ordinal);
            var version = bracket >= 0 ? line[..bracket].Trim() : line;
            var dot = version.IndexOf('.', StringComparison.Ordinal);
            if (dot > 0 && int.TryParse(version[..dot], out var major))
            {
                majors.Add(major);
            }
        }

        return majors.ToList();
    }
}
