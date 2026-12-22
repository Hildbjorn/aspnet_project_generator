using System.Reflection;

using Apg.Diagnostics;
using Apg.Generation;
using Apg.Model;

namespace Apg.Cli;

/// <summary>Точка входа CLI, отделённая от <c>Program.cs</c> ради тестируемости.</summary>
public static class ApgApp
{
    public static string Version
    {
        get
        {
            var informational = typeof(ApgApp).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                .InformationalVersion;
            if (string.IsNullOrWhiteSpace(informational))
            {
                return "0.0.0";
            }

            var plus = informational.IndexOf('+', StringComparison.Ordinal);
            return plus < 0 ? informational : informational[..plus];
        }
    }

    public static int Run(string[] args, TextWriter output, TextWriter error) =>
        Run(args, output, error, interactive: false);

    public static int Run(string[] args, TextWriter output, TextWriter error, bool interactive) =>
        RunAsync(args, output, error, interactive).GetAwaiter().GetResult();

    public static Task<int> RunAsync(string[] args, TextWriter output, TextWriter error) =>
        RunAsync(args, output, error, interactive: false);

    public static async Task<int> RunAsync(
        string[] args,
        TextWriter output,
        TextWriter error,
        bool interactive)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        var parsed = ArgParser.Parse(args);

        // Без аргументов в консоли (двойной клик по apg) запускаем мастер;
        // в CI и с перенаправленным вводом показываем справку.
        if (parsed.ShowHelp || (args.Length == 0 && !interactive))
        {
            HelpText.Write(output, Version);
            return ExitCodes.Ok;
        }

        if (parsed.ShowVersion)
        {
            output.WriteLine($"apg {Version}");
            return ExitCodes.Ok;
        }

        if (parsed.ShowSelfTest)
        {
            return RunSelfTest(output, error);
        }

        if (parsed.HasErrors)
        {
            foreach (var message in parsed.Errors)
            {
                error.WriteLine(message);
            }

            error.WriteLine("Справка: apg --help");
            return ExitCodes.Usage;
        }

        GenerationOptions options;
        try
        {
            var resolution = OptionsResolver.Resolve(
                parsed.Options,
                BuildContext(parsed.Options, parsed.DryRun, interactive));
            if (resolution.Options is not { } resolved)
            {
                foreach (var message in resolution.Errors)
                {
                    error.WriteLine(message);
                }

                return ExitCodes.Usage;
            }

            options = resolved;
        }
        catch (OperationCanceledException)
        {
            error.WriteLine("Прервано пользователем.");
            return ExitCodes.Interrupted;
        }

        ComposedProject project;
        try
        {
            var package = ScaffoldPackage.LoadEmbedded();
            project = new ProjectComposer(package).Compose(options);
        }
        catch (GenerationException exception)
        {
            error.WriteLine(exception.Message);
            return ExitCodes.Failure;
        }

        if (parsed.DryRun)
        {
            PlanWriter.Write(options, project.Files, output);
            return ExitCodes.Ok;
        }

        WriteStart(options, output);

        var started = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var generator = new ProjectGenerator(new CommandRunner(), output, error);
            var result = await generator.GenerateAsync(project, options);
            if (!result.Success)
            {
                error.WriteLine(result.Error);
                return ExitCodes.Failure;
            }

            started.Stop();

            // Порт мог занять другой процесс (часто на 8000 висит второй
            // dev-сервер): берём следующий свободный, чтобы сайт всё равно открылся.
            if (options.RunServer)
            {
                var freePort = NetworkPort.FindFree(options.Port);
                if (freePort == 0)
                {
                    error.WriteLine(
                        $"Порты {options.Port}–{Math.Min(65535, options.Port + NetworkPort.DefaultAttempts - 1)} заняты. " +
                        "Освободите порт или укажите другой --port.");
                    return ExitCodes.Failure;
                }

                if (freePort != options.Port)
                {
                    output.WriteLine($"Порт {options.Port} занят — использую {freePort}.");
                    options = options with { Port = freePort };
                }
            }

            WriteSummary(options, output, started.Elapsed);

            if (options.RunServer)
            {
                var server = new DevServerLauncher(output, error);
                return await server.RunAsync(project, options);
            }

            return ExitCodes.Ok;
        }
        catch (OperationCanceledException)
        {
            error.WriteLine("Прервано пользователем.");
            return ExitCodes.Interrupted;
        }
        catch (Exception exception) when (exception is GenerationException
            or IOException
            or UnauthorizedAccessException)
        {
            error.WriteLine(exception.Message);
            return ExitCodes.Failure;
        }
    }

    private static ResolveContext BuildContext(CliOptions options, bool dryRun, bool interactive)
    {
        var noColor = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR"))
            || string.Equals(Environment.GetEnvironmentVariable("TERM"), "dumb", StringComparison.OrdinalIgnoreCase);

        var plain = options.PlainOutput || noColor;

        return new ResolveContext
        {
            WorkingDirectory = Directory.GetCurrentDirectory(),
            InstalledSdkMajors = new DotnetSdkProbe(Environment.GetEnvironmentVariable("APG_DOTNET"))
                .GetInstalledMajors(),
            Interactive = interactive && !options.Yes,
            NoColorEnvironment = noColor,
            AllowNonEmptyTarget = dryRun,
            EnvAdminEmail = Environment.GetEnvironmentVariable("APG_ADMIN_EMAIL"),
            EnvAdminUsername = Environment.GetEnvironmentVariable("APG_ADMIN_USERNAME"),
            EnvAdminPassword = Environment.GetEnvironmentVariable("APG_ADMIN_PASSWORD"),
            Prompt = new ConsolePrompt(plain),
        };
    }

    private static void WriteStart(GenerationOptions options, TextWriter output)
    {
        output.WriteLine($"Генерация проекта {options.Name}");
        output.WriteLine($"  пресет: {options.PresetLabel}");
        output.WriteLine($"  фичи: {(options.Features.Count == 0 ? "нет" : Features.JoinIds(options.Features))}");
        output.WriteLine($"  авторизация: {options.Auth?.Id() ?? "нет"}");
        output.WriteLine($"  TFM: {options.Tfm}");
        output.WriteLine($"  каталог: {options.TargetDirectory}");

        foreach (var warning in options.Warnings)
        {
            output.WriteLine($"  внимание: {warning}");
        }

        output.WriteLine();
    }

    private static void WriteSummary(
        GenerationOptions options,
        TextWriter output,
        TimeSpan elapsed)
    {
        var url = $"http://127.0.0.1:{options.Port}";

        output.WriteLine();
        output.WriteLine($"Проект готов за {elapsed.TotalSeconds:0.0} с.");
        output.WriteLine($"  каталог: {options.TargetDirectory}");
        output.WriteLine($"  решение: {options.Name}.sln");

        if (options.CreateAdmin && !string.IsNullOrWhiteSpace(options.AdminEmail))
        {
            output.WriteLine($"  администратор: {ProjectGenerator.AdminLogin(options)}");
            output.WriteLine($"  база: {Path.Combine(options.TargetDirectory, "src", options.Name, "App_Data", "app.db")}");
        }

        output.WriteLine();
        output.WriteLine("Дальше:");
        output.WriteLine($"  dotnet run --project src/{options.Name}");
        if (options.Features.Contains(Feature.Tests))
        {
            output.WriteLine("  dotnet test");
        }

        if (options.Features.Contains(Feature.Format))
        {
            output.WriteLine("  dotnet format");
        }

        output.WriteLine($"  сайт: {url}");
    }

    private static int RunSelfTest(TextWriter output, TextWriter error)
    {
        var result = ScaffoldSelfTest.Run();
        output.WriteLine($"Самопроверка apg {Version}");
        foreach (var detail in result.Details)
        {
            output.WriteLine($"  {detail}");
        }

        if (result.Success)
        {
            output.WriteLine("OK");
            return ExitCodes.Ok;
        }

        error.WriteLine("FAILED");
        return ExitCodes.Failure;
    }
}
