using Apg.Model;

namespace Apg.Generation;

public sealed record GenerationStepResult(bool Success, string? Error);

/// <summary>
/// Записывает собранный проект на диск и приводит его в рабочее состояние:
/// решение, restore, build, тесты. Админ и миграции — задача фазы 3.
/// </summary>
public sealed class ProjectGenerator(
    ICommandRunner runner,
    TextWriter output,
    TextWriter error)
{
    private readonly ICommandRunner _runner = runner;

    public async Task<GenerationStepResult> GenerateAsync(
        ComposedProject project,
        GenerationOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(options);

        var written = ProjectWriter.Write(project);
        output.WriteLine($"  файлов записано: {written.Count}");

        var sln = await CreateSolutionAsync(project, cancellationToken);
        if (!sln.Success)
        {
            return sln;
        }

        var restore = await RunDotnetAsync(
            project,
            ["restore", project.SolutionFileName, "--nologo"],
            "restore",
            cancellationToken);
        if (!restore.Success)
        {
            return restore;
        }

        var build = await RunDotnetAsync(
            project,
            ["build", project.SolutionFileName, "--no-restore", "--nologo"],
            "build",
            cancellationToken);
        if (!build.Success)
        {
            return build;
        }

        if (project.HasTests)
        {
            var tests = await RunDotnetAsync(
                project,
                ["test", project.SolutionFileName, "--no-build", "--nologo"],
                "test",
                cancellationToken);
            if (!tests.Success)
            {
                return tests;
            }
        }

        return new GenerationStepResult(true, null);
    }

    private async Task<GenerationStepResult> CreateSolutionAsync(
        ComposedProject project,
        CancellationToken cancellationToken)
    {
        var create = await RunDotnetAsync(
            project,
            ["new", "sln", "--name", project.ProjectName, "--format", "sln", "--force"],
            "sln",
            cancellationToken);
        if (!create.Success)
        {
            return create;
        }

        var projects = new List<string> { project.ProjectFileRelativePath };
        if (project.HasTests)
        {
            projects.Add(project.TestProjectFileRelativePath);
        }

        return await RunDotnetAsync(
            project,
            ["sln", project.SolutionFileName, "add", .. projects],
            "sln add",
            cancellationToken);
    }

    private async Task<GenerationStepResult> RunDotnetAsync(
        ComposedProject project,
        IReadOnlyList<string> arguments,
        string label,
        CancellationToken cancellationToken)
    {
        output.WriteLine($"  {label}: dotnet {string.Join(' ', arguments)}");

        var result = await _runner.RunAsync(
            "dotnet",
            arguments,
            project.TargetDirectory,
            environment: new Dictionary<string, string?>
            {
                ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1",
                ["DOTNET_NOLOGO"] = "1",
                ["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1",
            },
            cancellationToken);

        if (result.Success)
        {
            return new GenerationStepResult(true, null);
        }

        var details = Tail(result.Combined, 25);
        if (!string.IsNullOrWhiteSpace(details))
        {
            error.WriteLine(details);
        }

        return new GenerationStepResult(
            false,
            $"Шаг «{label}» завершился с кодом {result.ExitCode}.");
    }

    private static string Tail(string value, int lines)
    {
        var all = value
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);

        return string.Join(Environment.NewLine, all.TakeLast(lines));
    }
}
