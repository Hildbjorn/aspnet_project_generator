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

            var plus = informational.IndexOf('+');
            return plus < 0 ? informational : informational[..plus];
        }
    }

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        if (args.Length == 0)
        {
            WriteHelp(output);
            return ExitCodes.Ok;
        }

        foreach (var arg in args)
        {
            switch (arg)
            {
                case "--version":
                    output.WriteLine($"apg {Version}");
                    return ExitCodes.Ok;

                case "-h":
                case "--help":
                    WriteHelp(output);
                    return ExitCodes.Ok;

                case "--self-test":
                    return RunSelfTest(output, error);

                case "--dry-run":
                    WriteDryRun(output);
                    return ExitCodes.Ok;

                // Флаги вывода принимаем уже сейчас: цветов в фазе 0 всё равно нет.
                case "--plain":
                case "--no-color":
                case "-v":
                case "--verbose":
                    continue;

                default:
                    error.WriteLine($"Неизвестный параметр: {arg}");
                    error.WriteLine("Справка: apg --help");
                    return ExitCodes.Usage;
            }
        }

        WriteHelp(output);
        return ExitCodes.Ok;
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

    private static void WriteDryRun(TextWriter output)
    {
        output.WriteLine($"apg {Version} — режим --dry-run");
        output.WriteLine($"Целевой каталог: {Directory.GetCurrentDirectory()}");
        output.WriteLine("Мастер и генерация появятся в следующих фазах; запись на диск не выполнялась.");
    }

    private static void WriteHelp(TextWriter output)
    {
        output.WriteLine("apg — генератор ASP.NET Core проектов");
        output.WriteLine();
        output.WriteLine("Использование:");
        output.WriteLine("  apg [параметры]");
        output.WriteLine();
        output.WriteLine("Параметры:");
        output.WriteLine("  --dry-run     показать план, ничего не записывая");
        output.WriteLine("  --self-test   проверить встроенные ресурсы и выйти");
        output.WriteLine("  --plain       вывод без цветов и анимации (пока no-op)");
        output.WriteLine("  -v, --verbose подробный вывод (пока no-op)");
        output.WriteLine("  --version     показать версию");
        output.WriteLine("  -h, --help    показать эту справку");
        output.WriteLine();
        output.WriteLine("Мастер генерации и флаги состава появятся в следующих фазах.");
    }
}
