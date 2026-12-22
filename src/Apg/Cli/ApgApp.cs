using System.Reflection;
using Apg.Diagnostics;

namespace Apg.Cli;

/// <summary>Точка входа CLI, отделённая от <c>Program.cs</c> ради тестируемости.</summary>
public static class ApgApp
{
    public static string Version
    {
        get
        {
            var informational = typeof(ApgApp).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (string.IsNullOrWhiteSpace(informational))
            {
                return "0.0.0";
            }

            var plus = informational.IndexOf('+', StringComparison.Ordinal);
            return plus < 0 ? informational : informational[..plus];
        }
    }

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        var parsed = ArgParser.Parse(args);

        if (parsed.ShowHelp)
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

        if (!parsed.DryRun)
        {
            HelpText.Write(output, Version);
            output.WriteLine();
            output.WriteLine("Генерация появится в фазе 2. Пока доступен --dry-run с полным набором флагов.");
            return ExitCodes.Ok;
        }

        ResolveResult resolution;
        try
        {
            resolution = OptionsResolver.Resolve(parsed.Options, BuildContext(parsed.Options));
        }
        catch (OperationCanceledException)
        {
            error.WriteLine("Прервано пользователем.");
            return ExitCodes.Interrupted;
        }

        if (resolution.Options is not { } options)
        {
            foreach (var message in resolution.Errors)
            {
                error.WriteLine(message);
            }

            return ExitCodes.Usage;
        }

        PlanWriter.Write(options, output);
        return ExitCodes.Ok;
    }

    private static ResolveContext BuildContext(CliOptions options)
    {
        var noColor = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR"))
            || string.Equals(Environment.GetEnvironmentVariable("TERM"), "dumb", StringComparison.OrdinalIgnoreCase);

        var plain = options.PlainOutput || noColor;

        return new ResolveContext
        {
            WorkingDirectory = Directory.GetCurrentDirectory(),
            InstalledSdkMajors = new DotnetSdkProbe(Environment.GetEnvironmentVariable("APG_DOTNET"))
                .GetInstalledMajors(),
            Interactive = !options.Yes && !Console.IsInputRedirected,
            NoColorEnvironment = noColor,
            EnvAdminEmail = Environment.GetEnvironmentVariable("APG_ADMIN_EMAIL"),
            EnvAdminUsername = Environment.GetEnvironmentVariable("APG_ADMIN_USERNAME"),
            EnvAdminPassword = Environment.GetEnvironmentVariable("APG_ADMIN_PASSWORD"),
            Prompt = new ConsolePrompt(plain),
        };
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
