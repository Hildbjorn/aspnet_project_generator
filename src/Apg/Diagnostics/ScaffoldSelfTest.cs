using System.Text;
using System.Text.RegularExpressions;

using Apg.Generation;
using Apg.Model;

namespace Apg.Diagnostics;

public sealed record SelfTestResult(bool Success, IReadOnlyList<string> Details);

/// <summary>
/// Проверка встроенного scaffold.zip и композиции проектов без записи на диск.
/// </summary>
public static partial class ScaffoldSelfTest
{
    public const string ResourceName = "Apg.Resources.scaffold.zip";

    private static readonly string[] RequiredEntries =
    [
        "base/",
        "plain/",
        "features/api/",
        "features/chartjs/",
        "features/tests/",
        "features/format/",
        "features/auth_identity/",
        "features/auth_custom/",
        "migrations/auth_identity/",
        "migrations/auth_custom/",
    ];

    private static readonly string[] RequiredBaseFiles =
    [
        "base/README.md",
        "base/.gitignore",
        "base/THIRD-PARTY-NOTICES.md",
        "base/src/__PROJECT_NAME__/__PROJECT_NAME__.csproj",
        "base/src/__PROJECT_NAME__/Program.cs",
        "base/src/__PROJECT_NAME__/appsettings.json",
        "base/src/__PROJECT_NAME__/appsettings.Development.json",
        "base/src/__PROJECT_NAME__/Properties/launchSettings.json",
        "base/src/__PROJECT_NAME__/Data/AppDbContext.cs",
        "base/src/__PROJECT_NAME__/Data/DbSeeder.cs",
        "base/src/__PROJECT_NAME__/Services/DevEmailSender.cs",
        "base/src/__PROJECT_NAME__/Services/CaptchaService.cs",
        "base/src/__PROJECT_NAME__/Endpoints/CaptchaEndpoints.cs",
        "base/src/__PROJECT_NAME__/Pages/Index.cshtml",
        "base/src/__PROJECT_NAME__/Pages/Error.cshtml",
        "base/src/__PROJECT_NAME__/Pages/Account/PasswordReset.cshtml",
        "base/src/__PROJECT_NAME__/Pages/Account/PasswordResetConfirm.cshtml",
        "base/src/__PROJECT_NAME__/Pages/Account/Users.cshtml",
        "base/src/__PROJECT_NAME__/Pages/Account/Logout.cshtml",
        "base/src/__PROJECT_NAME__/Pages/Account/AccessDenied.cshtml",
        "base/src/__PROJECT_NAME__/Pages/Shared/_Messages.cshtml",
        "base/src/__PROJECT_NAME__/Pages/Shared/_Layout.cshtml",
        "base/src/__PROJECT_NAME__/Services/RussianIdentityErrorDescriber.cs",
        "base/src/__PROJECT_NAME__/wwwroot/css/main.css",
        "base/src/__PROJECT_NAME__/wwwroot/lib/bootstrap/js/bootstrap.bundle.min.js",
        "base/src/__PROJECT_NAME__/wwwroot/lib/bootstrap-icons/bootstrap-icons.css",
        "base/src/__PROJECT_NAME__/wwwroot/lib/htmx/htmx.min.js",
        "base/src/__PROJECT_NAME__/wwwroot/fonts/Roboto/Roboto-Regular.ttf",
        "base/src/__PROJECT_NAME__/wwwroot/img/favicon.ico",
        "base/src/__PROJECT_NAME__/wwwroot/js/app.js",
        "base/src/__PROJECT_NAME__/wwwroot/scss/main.scss",
    ];

    private static readonly string[] RequiredFeatureFiles =
    [
        "features/api/src/__PROJECT_NAME__/Endpoints/ApiEndpoints.cs",
        "features/chartjs/src/__PROJECT_NAME__/wwwroot/lib/chartjs/chart.umd.min.js",
        "features/chartjs/src/__PROJECT_NAME__/wwwroot/css/chartjs.css",
        "features/chartjs/src/__PROJECT_NAME__/wwwroot/js/chartjs-init.js",
        "features/tests/src/__PROJECT_NAME__.Tests/__PROJECT_NAME__.Tests.csproj",
        "features/tests/src/__PROJECT_NAME__.Tests/SmokeTests.cs",
        "features/tests/src/__PROJECT_NAME__.Tests/AccountTests.cs",
        "features/tests/src/__PROJECT_NAME__.Tests/Support/TestAppFactory.cs",
        "features/tests/src/__PROJECT_NAME__.Tests/Support/FakeCaptchaService.cs",
        "features/tests/src/__PROJECT_NAME__.Tests/Support/TestHttp.cs",
        "features/tests/src/__PROJECT_NAME__.Tests/Support/TestImages.cs",
        "features/format/.editorconfig",
        "features/auth_identity/src/__PROJECT_NAME__/Data/ApplicationUser.cs",
        "features/auth_identity/src/__PROJECT_NAME__/Pages/Account/Login.cshtml",
        "features/auth_identity/src/__PROJECT_NAME__/Pages/Account/Signup.cshtml",
        "features/auth_identity/src/__PROJECT_NAME__/Pages/Account/Profile.cshtml",
        "features/auth_identity/src/__PROJECT_NAME__/Pages/Account/ConfirmEmail.cshtml",
        "features/auth_custom/src/__PROJECT_NAME__/Data/ApplicationUser.cs",
        "features/auth_custom/src/__PROJECT_NAME__/Pages/Account/Login.cshtml",
        "features/auth_custom/src/__PROJECT_NAME__/Pages/Account/Signup.cshtml",
        "features/auth_custom/src/__PROJECT_NAME__/Pages/Account/Profile.cshtml",
        "features/auth_custom/src/__PROJECT_NAME__/Pages/Account/ConfirmEmail.cshtml",
        "features/auth_custom/src/__PROJECT_NAME__/Endpoints/AvatarEndpoints.cs",
        "migrations/auth_custom/src/__PROJECT_NAME__/Data/Migrations/20260101000000_InitialCreate.cs",
        "migrations/auth_custom/src/__PROJECT_NAME__/Data/Migrations/AppDbContextModelSnapshot.cs",
        "migrations/auth_identity/src/__PROJECT_NAME__/Data/Migrations/20260101000000_InitialCreate.cs",
        "migrations/auth_identity/src/__PROJECT_NAME__/Data/Migrations/AppDbContextModelSnapshot.cs",
    ];

    public static SelfTestResult Run()
    {
        var details = new List<string>();
        var success = true;

        void Fail(string message)
        {
            success = false;
            details.Add(message);
        }

        ScaffoldPackage package;
        try
        {
            package = ScaffoldPackage.LoadEmbedded();
        }
        catch (GenerationException exception)
        {
            return new SelfTestResult(false, [exception.Message]);
        }

        var totalBytes = package.Files.Values.Sum(content => (long)content.Length);
        details.Add($"scaffold.zip: {package.Files.Count} файлов, {totalBytes} байт");

        foreach (var entry in RequiredEntries)
        {
            if (!package.Files.Keys.Any(path => path.StartsWith(entry, StringComparison.Ordinal)))
            {
                Fail($"нет обязательного каталога в scaffold: {entry}");
            }
        }

        foreach (var path in RequiredBaseFiles.Concat(RequiredFeatureFiles))
        {
            if (!package.Files.ContainsKey(path))
            {
                Fail($"нет обязательного файла в scaffold: {path}");
            }
        }

        // Баланс маркеров и отсутствие «хвостов» при обоих наборах фич.
        foreach (var (path, content) in package.Files)
        {
            if (!TextFileRules.IsText(path))
            {
                continue;
            }

            var text = Encoding.UTF8.GetString(content);
            foreach (var enabled in new[]
                     {
                         (IReadOnlySet<string>)new HashSet<string>(StringComparer.Ordinal),
                         FeatureMarkers.KnownFeatures,
                     })
            {
                try
                {
                    var rendered = FeatureMarkers.Render(path, text, enabled);
                    if (FeatureMarkers.ContainsMarker(rendered))
                    {
                        Fail($"{path}: после рендера остались маркеры feature");
                    }
                }
                catch (GenerationException exception)
                {
                    Fail(exception.Message);
                }
            }
        }

        var plain = BuildOptions(Preset.Plain, AuthMode.Custom);
        var minimal = BuildOptions(Preset.Minimal, AuthMode.Custom);
        var full = BuildOptions(Preset.Full, AuthMode.Custom);

        CheckComposition(package, plain, details, Fail, project =>
        {
            MustHave(project, "src/SmokeShop/SmokeShop.csproj");
            MustHave(project, "src/SmokeShop/Program.cs");
            MustNotHave(project, "src/SmokeShop/Data/AppDbContext.cs");
            MustNotHave(project, "src/SmokeShop/Data/ApplicationUser.cs");
            MustNotHave(project, "src/SmokeShop/Pages/Index.cshtml");
            MustNotHave(project, "src/SmokeShop/wwwroot/css/main.css");
            if (project.Files.Any(file => file.RelativePath.StartsWith("src/SmokeShop/wwwroot/", StringComparison.Ordinal)))
            {
                throw new GenerationException("plain-проект не должен содержать wwwroot.");
            }
        });

        CheckComposition(package, minimal, details, Fail, project =>
        {
            MustHave(project, "src/SmokeShop/Data/AppDbContext.cs");
            MustHave(project, "src/SmokeShop/Data/ApplicationUser.cs");
            MustHave(project, "src/SmokeShop/Data/Migrations/20260101000000_InitialCreate.cs");
            MustHave(project, "src/SmokeShop/Data/Migrations/AppDbContextModelSnapshot.cs");
            MustHave(project, "src/SmokeShop/Pages/Index.cshtml");
            MustHave(project, "src/SmokeShop/wwwroot/css/main.css");
            MustNotHave(project, "src/SmokeShop/Endpoints/ApiEndpoints.cs");
            MustNotHave(project, "src/SmokeShop/wwwroot/css/chartjs.css");
            MustNotHave(project, "src/SmokeShop.Tests/SmokeShop.Tests.csproj");
            MustNotHave(project, ".editorconfig");
        });

        // Оба режима auth должны получать свою пару миграций и полный набор страниц аккаунта.
        foreach (var auth in new[] { AuthMode.Custom, AuthMode.Identity })
        {
            CheckComposition(package, BuildOptions(Preset.Minimal, auth), details, Fail, project =>
            {
                MustHave(project, "src/SmokeShop/Data/Migrations/20260101000000_InitialCreate.cs");

                foreach (var page in new[]
                         {
                             "Login", "Signup", "Logout", "Profile", "Users",
                             "PasswordReset", "PasswordResetConfirm", "ConfirmEmail", "AccessDenied",
                         })
                {
                    MustHave(project, $"src/SmokeShop/Pages/Account/{page}.cshtml");
                    MustHave(project, $"src/SmokeShop/Pages/Account/{page}.cshtml.cs");
                }

                if (auth == AuthMode.Custom)
                {
                    MustHave(project, "src/SmokeShop/Endpoints/AvatarEndpoints.cs");
                }
                else
                {
                    MustNotHave(project, "src/SmokeShop/Endpoints/AvatarEndpoints.cs");
                }
            });
        }

        CheckComposition(package, full, details, Fail, project =>
        {
            MustHave(project, "src/SmokeShop/Endpoints/ApiEndpoints.cs");
            MustHave(project, "src/SmokeShop/wwwroot/lib/chartjs/chart.umd.min.js");
            MustHave(project, "src/SmokeShop/wwwroot/css/chartjs.css");
            MustHave(project, "src/SmokeShop.Tests/SmokeShop.Tests.csproj");
            MustHave(project, ".editorconfig");
            MustHave(project, ".config/dotnet-tools.json");
            MustHave(project, "global.json");
        });

        details.Add(success
            ? "состав scaffold и композиция проектов корректны"
            : "самопроверка нашла ошибки");
        return new SelfTestResult(success, details);
    }

    private static void CheckComposition(
        ScaffoldPackage package,
        GenerationOptions options,
        List<string> details,
        Action<string> fail,
        Action<ComposedProject> check)
    {
        try
        {
            var project = new ProjectComposer(package).Compose(options);

            foreach (var file in project.Files)
            {
                if (!file.IsText)
                {
                    continue;
                }

                var text = Encoding.UTF8.GetString(file.Content);
                if (FeatureMarkers.ContainsMarker(text))
                {
                    fail($"{file.RelativePath}: остались маркеры feature после композиции");
                }

                if (Placeholder().IsMatch(text))
                {
                    fail($"{file.RelativePath}: остался плейсхолдер {Placeholder().Match(text).Value}");
                }
            }

            if (project.Files.Any(file => file.RelativePath.Contains("__", StringComparison.Ordinal)))
            {
                fail("в именах файлов остались плейсхолдеры __*__");
            }

            if (project.Files.Any(file => file.IsText
                && StreamingVersion().IsMatch(Encoding.UTF8.GetString(file.Content))))
            {
                fail("в PackageReference осталась явная Version — версии должны быть в Directory.Packages.props");
            }

            check(project);
            details.Add(
                $"{options.PresetLabel}/{options.Auth?.Id() ?? "none"}: " +
                $"{project.Files.Count} файлов, проверка состава пройдена");
        }
        catch (Exception exception) when (exception is GenerationException
            or ArgumentException
            or IOException)
        {
            fail($"{options.PresetLabel}: {exception.Message}");
        }
    }

    private static GenerationOptions BuildOptions(Preset preset, AuthMode auth) =>
        new()
        {
            Name = "SmokeShop",
            SiteName = "Smoke Shop",
            TargetDirectory = Path.Combine(Path.GetTempPath(), "apg-self-test", preset.Id()),
            Preset = preset,
            Features = Presets.FeaturesOf(preset),
            Auth = preset == Preset.Plain ? null : auth,
            Framework = FrameworkChoice.Net10,
            Port = 8000,
            RunServer = false,
            OpenBrowser = false,
            PlainOutput = false,
            Verbose = false,
            NoGlobalJson = false,
            CreateAdmin = false,
            Warnings = [],
        };

    private static void MustHave(ComposedProject project, string path)
    {
        if (!project.Files.Any(file => file.RelativePath == path))
        {
            throw new GenerationException($"ожидался файл {path}.");
        }
    }

    private static void MustNotHave(ComposedProject project, string path)
    {
        if (project.Files.Any(file => file.RelativePath == path))
        {
            throw new GenerationException($"файл {path} не должен попадать в проект.");
        }
    }

    [GeneratedRegex(@"__[A-Z][A-Z0-9_]*__")]
    private static partial Regex Placeholder();

    [GeneratedRegex("""<PackageReference[^>]*\sVersion\s*=""")]
    private static partial Regex StreamingVersion();
}
