namespace Apg.Cli;

public static class HelpText
{
    public static void Write(TextWriter output, string version)
    {
        output.WriteLine($"apg {version} — генератор ASP.NET Core проектов");
        output.WriteLine();
        output.WriteLine("Использование:");
        output.WriteLine("  apg [параметры]");
        output.WriteLine();
        output.WriteLine("Проект:");
        output.WriteLine("  --target DIR          каталог проекта (по умолчанию текущий)");
        output.WriteLine("  --name NAME           имя проекта (C#-идентификатор)");
        output.WriteLine("  --port PORT           порт dev-сервера (по умолчанию 8000)");
        output.WriteLine("  --preset NAME         plain | minimal | standard | chartjs | full");
        output.WriteLine("  --auth MODE           identity | custom");
        output.WriteLine("  --framework MAJOR     10 | 11 (8/9 — legacy, с предупреждением)");
        output.WriteLine("  --api / --no-api      Minimal API (/api/health, /api/me)");
        output.WriteLine("  --chartjs / --no-chartjs");
        output.WriteLine("  --tests / --no-tests");
        output.WriteLine("  --format / --no-format");
        output.WriteLine("  --admin-email EMAIL   e-mail администратора");
        output.WriteLine("  --admin-username NAME username администратора (identity)");
        output.WriteLine("  --no-admin            не создавать администратора");
        output.WriteLine("  --no-global-json      не создавать global.json");
        output.WriteLine("  --no-run, --no-runserver  не запускать сервер");
        output.WriteLine("  --no-browser          не открывать браузер");
        output.WriteLine("  --yes                 принять значения по умолчанию (CI)");
        output.WriteLine();
        output.WriteLine("Прочее:");
        output.WriteLine("  --dry-run             показать план, ничего не записывая");
        output.WriteLine("  --self-test           проверить встроенные ресурсы и выйти");
        output.WriteLine("  --plain, --no-color   вывод без цветов");
        output.WriteLine("  -v, --verbose         подробный вывод");
        output.WriteLine("  --version             показать версию");
        output.WriteLine("  -h, --help            показать эту справку");
        output.WriteLine();
        output.WriteLine("Переменные окружения: APG_ADMIN_EMAIL, APG_ADMIN_USERNAME,");
        output.WriteLine("APG_ADMIN_PASSWORD, APG_DOTNET, NO_COLOR.");
    }
}
