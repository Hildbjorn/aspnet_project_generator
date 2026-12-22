using Apg.Model;

namespace Apg.Generation;

public sealed record GenerationStepResult(bool Success, string? Error);

/// <summary>
/// Записывает собранный проект на диск и приводит его в рабочее состояние:
/// решение, restore, build, тесты, креды администратора и сид БД.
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

        if (options.CreateAdmin)
        {
            var secretsPath = WriteAdminSecrets(project, options);
            output.WriteLine($"  user-secrets: {secretsPath}");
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

        if (options.CreateAdmin)
        {
            var seed = await SeedAdminAsync(project, options, cancellationToken);
            if (!seed.Success)
            {
                return seed;
            }

            output.WriteLine($"  администратор создан: {AdminLogin(options)}");
        }

        return new GenerationStepResult(true, null);
    }

    /// <summary>Логин администратора так, как его увидит пользователь.</summary>
    public static string AdminLogin(GenerationOptions options) =>
        options.Auth == AuthMode.Custom
            ? options.AdminEmail ?? string.Empty
            : options.AdminUsername ?? options.AdminEmail ?? string.Empty;

    private static string WriteAdminSecrets(ComposedProject project, GenerationOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.AdminEmail))
        {
            throw new GenerationException("Не задан e-mail администратора.");
        }

        var password = options.AdminPassword;
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new GenerationException("Не задан пароль администратора.");
        }

        var userName = options.Auth == AuthMode.Custom
            ? options.AdminEmail
            : options.AdminUsername ?? "admin";

        return UserSecretsWriter.Write(project.UserSecretsId, options.AdminEmail, userName, password);
    }

    private async Task<GenerationStepResult> SeedAdminAsync(
        ComposedProject project,
        GenerationOptions options,
        CancellationToken cancellationToken)
    {
        var userName = options.Auth == AuthMode.Custom
            ? options.AdminEmail
            : options.AdminUsername ?? "admin";

        return await RunDotnetAsync(
            project,
            ["run", "--project", project.ProjectFileRelativePath, "--no-build", "--", "--seed-admin"],
            "seed-admin",
            cancellationToken,
            new Dictionary<string, string?>
            {
                ["App__SeedAdmin__Email"] = options.AdminEmail,
                ["App__SeedAdmin__UserName"] = userName,
                ["App__SeedAdmin__Password"] = options.AdminPassword,
                ["ASPNETCORE_ENVIRONMENT"] = "Development",
            });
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
        CancellationToken cancellationToken,
        IReadOnlyDictionary<string, string?>? extraEnvironment = null)
    {
        output.WriteLine($"  {label}: dotnet {string.Join(' ', arguments)}");

        var environment = new Dictionary<string, string?>
        {
            ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1",
            ["DOTNET_NOLOGO"] = "1",
            ["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1",
        };

        if (extraEnvironment is not null)
        {
            foreach (var (key, value) in extraEnvironment)
            {
                environment[key] = value;
            }
        }

        var result = await _runner.RunAsync(
            "dotnet",
            arguments,
            project.TargetDirectory,
            environment: environment,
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
