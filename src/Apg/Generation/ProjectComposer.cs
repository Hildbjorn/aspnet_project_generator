using System.Text;

using Apg.Model;

namespace Apg.Generation;

public sealed record ProjectFile(string RelativePath, byte[] Content)
{
    public bool IsText => TextFileRules.IsText(RelativePath);
}

public sealed record ComposedProject(
    string ProjectName,
    string RootNamespace,
    string SiteName,
    string TargetDirectory,
    bool IsPlain,
    bool HasTests,
    string UserSecretsId,
    IReadOnlyList<ProjectFile> Files)
{
    public int TextFileCount => Files.Count(file => file.IsText);

    public string SolutionFileName => ProjectName + ".sln";

    public string ProjectFileRelativePath =>
        $"src/{ProjectName}/{ProjectName}.csproj";

    public string TestProjectFileRelativePath =>
        $"src/{ProjectName}.Tests/{ProjectName}.Tests.csproj";
}

/// <summary>Собирает проект в память: overlay scaffold, маркеры, плейсхолдеры, конфиги.</summary>
public sealed class ProjectComposer(ScaffoldPackage package)
{
    private static readonly string[] ForbiddenPatterns =
    [
        "wwwroot/lib/jquery",
        "wwwroot/css/site.css",
        "wwwroot/js/site.js",
        "Pages/Privacy",
        "_ValidationScriptsPartial.cshtml",
        "wwwroot/lib/bootstrap/css/bootstrap.css",
        "wwwroot/css/bootstrap.css",
    ];

    public ComposedProject Compose(GenerationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var isPlain = options.Preset == Preset.Plain;
        var enabled = new HashSet<string>(StringComparer.Ordinal);

        foreach (var feature in options.Features)
        {
            enabled.Add(feature.Id());
        }

        if (!isPlain)
        {
            if (options.Auth is not { } auth)
            {
                throw new GenerationException("Для не-plain проекта не выбран режим авторизации.");
            }

            enabled.Add("auth_" + auth.Id());
        }

        var secretsId = $"{options.Name}-{Guid.NewGuid():D}";
        var replacements = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["__PROJECT_NAME__"] = options.Name,
            ["__ROOT_NAMESPACE__"] = options.Name,
            ["__SITE_NAME__"] = options.SiteName,
            ["__USER_SECRETS_ID__"] = secretsId,
            ["__TFM__"] = options.Tfm,
            ["__SDK_VERSION__"] = $"{options.Framework.Major()}.0.100",
            ["__EF_VERSION__"] = PackageVersions.EntityFrameworkCore(options.Framework),
            ["__TESTING_VERSION__"] = PackageVersions.AspNetCoreTesting(options.Framework),
        };

        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);

        Overlay(files, isPlain ? "plain/" : "base/", enabled, replacements);
        if (!isPlain)
        {
            foreach (var feature in Features.Order)
            {
                if (enabled.Contains(feature.Id()))
                {
                    Overlay(files, $"features/{feature.Id()}/", enabled, replacements);
                }
            }

            Overlay(files, "features/auth_" + options.Auth!.Value.Id() + "/", enabled, replacements);
            Overlay(files, "migrations/auth_" + options.Auth.Value.Id() + "/", enabled, replacements);
        }

        foreach (var (path, content) in ProjectConfigFiles.Create(options))
        {
            files[path] = Encoding.UTF8.GetBytes(content);
        }

        Validate(files, options, isPlain);
        ValidateJson(files);

        var ordered = files
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => new ProjectFile(entry.Key, entry.Value))
            .ToArray();

        return new ComposedProject(
            options.Name,
            options.Name,
            options.SiteName,
            options.TargetDirectory,
            isPlain,
            options.Features.Contains(Feature.Tests),
            secretsId,
            ordered);
    }

    private void Overlay(
        Dictionary<string, byte[]> files,
        string prefix,
        IReadOnlySet<string> enabled,
        IReadOnlyDictionary<string, string> replacements)
    {
        foreach (var (relative, raw) in package.Under(prefix))
        {
            if (IsServiceFile(relative))
            {
                continue;
            }

            var path = ReplaceAll(relative, replacements);
            if (TextFileRules.IsText(relative))
            {
                var text = Encoding.UTF8.GetString(raw);
                text = FeatureMarkers.Render(relative, text, enabled);
                text = ReplaceAll(text, replacements);
                files[path] = Encoding.UTF8.GetBytes(text);
            }
            else
            {
                files[path] = raw;
            }
        }
    }

    private static void Validate(
        IReadOnlyDictionary<string, byte[]> files,
        GenerationOptions options,
        bool isPlain)
    {
        var projectDir = $"src/{options.Name}";

        Require(files, $"{projectDir}/{options.Name}.csproj");
        Require(files, $"{projectDir}/Program.cs");
        Require(files, "README.md");
        Require(files, ".gitignore");
        Require(files, "Directory.Build.props");
        Require(files, "Directory.Packages.props");

        if (isPlain)
        {
            Reject(files, $"{projectDir}/Data/AppDbContext.cs");
        }
        else
        {
            Require(files, $"{projectDir}/Data/AppDbContext.cs");
            Require(files, $"{projectDir}/Data/ApplicationUser.cs");
            Require(files, $"{projectDir}/Data/Migrations/20260101000000_InitialCreate.cs");
            Require(files, $"{projectDir}/Data/Migrations/AppDbContextModelSnapshot.cs");
            Require(files, $"{projectDir}/Services/DevEmailSender.cs");
            Require(files, $"{projectDir}/Pages/Index.cshtml");
            Require(files, $"{projectDir}/appsettings.Development.json");
        }

        if (options.Features.Contains(Feature.Tests))
        {
            Require(files, $"src/{options.Name}.Tests/{options.Name}.Tests.csproj");
        }

        if (options.Features.Contains(Feature.Format))
        {
            Require(files, ".editorconfig");
        }

        var forbidden = files.Keys
            .Where(path => ForbiddenPatterns.Any(pattern =>
                path.Contains(pattern, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        if (forbidden.Length > 0)
        {
            throw new GenerationException(
                "В scaffold попали запрещённые файлы: " + string.Join(", ", forbidden) +
                ". Удалите их из scaffold, генератор не скрывает такие ошибки.");
        }
    }

    private static void ValidateJson(IReadOnlyDictionary<string, byte[]> files)
    {
        foreach (var (path, content) in files)
        {
            if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var text = Encoding.UTF8.GetString(content);
            try
            {
                System.Text.Json.JsonDocument.Parse(text).Dispose();
            }
            catch (System.Text.Json.JsonException exception)
            {
                throw new GenerationException($"{path}: некорректный JSON — {exception.Message}");
            }
        }
    }

    private static void Require(IReadOnlyDictionary<string, byte[]> files, string path)
    {
        if (!files.ContainsKey(path))
        {
            throw new GenerationException($"В scaffold отсутствует обязательный файл: {path}");
        }
    }

    private static void Reject(IReadOnlyDictionary<string, byte[]> files, string path)
    {
        if (files.ContainsKey(path))
        {
            throw new GenerationException($"Файл {path} не должен попадать в plain-проект.");
        }
    }

    private static bool IsServiceFile(string path)
    {
        if (path.EndsWith(".gitkeep", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".DS_Store", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".user", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith("Thumbs.db", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return path
            .Split('/')
            .Any(segment => segment.Equals("bin", StringComparison.OrdinalIgnoreCase)
                || segment.Equals("obj", StringComparison.OrdinalIgnoreCase)
                || segment.Equals(".vs", StringComparison.OrdinalIgnoreCase)
                || segment.Equals(".idea", StringComparison.OrdinalIgnoreCase));
    }

    private static string ReplaceAll(string value, IReadOnlyDictionary<string, string> replacements)
    {
        foreach (var (old, replacement) in replacements)
        {
            value = value.Replace(old, replacement, StringComparison.Ordinal);
        }

        return value;
    }
}

public static class PackageVersions
{
    public static string EntityFrameworkCore(FrameworkChoice framework) => framework.Major() switch
    {
        8 => "8.0.34",
        9 => "9.0.23",
        10 => "10.0.16",
        11 => "11.0.1",
        _ => throw new ArgumentOutOfRangeException(nameof(framework), framework, null),
    };

    public static string AspNetCoreTesting(FrameworkChoice framework) => framework.Major() switch
    {
        8 => "8.0.34",
        9 => "9.0.23",
        10 => "10.0.16",
        11 => "11.0.1",
        _ => throw new ArgumentOutOfRangeException(nameof(framework), framework, null),
    };

    public const string Xunit = "2.9.3";
    public const string XunitRunner = "3.1.5";
    public const string TestSdk = "18.13.0";
    public const string EdiCaptcha = "6.1.0";
}

/// <summary>Корневые файлы, которые зависят от TFM, версий пакетов и выбранных фич.</summary>
public static class ProjectConfigFiles
{
    public static IReadOnlyDictionary<string, string> Create(GenerationOptions options)
    {
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        var ef = PackageVersions.EntityFrameworkCore(options.Framework);
        var isPlain = options.Preset == Preset.Plain;

        files["Directory.Build.props"] = BuildProps(options);
        files["Directory.Packages.props"] = PackagesProps(options, ef);

        if (!options.NoGlobalJson)
        {
            files["global.json"] = GlobalJson(options);
        }

        if (!isPlain)
        {
            files[".config/dotnet-tools.json"] = DotnetTools(ef);
        }

        return files;
    }

    private static string BuildProps(GenerationOptions options)
    {
        var builder = new StringBuilder();
        builder.AppendLine("<Project>");
        builder.AppendLine();
        builder.AppendLine("  <PropertyGroup>");
        builder.AppendLine($"    <TargetFramework>{options.Tfm}</TargetFramework>");
        builder.AppendLine("    <Nullable>enable</Nullable>");
        builder.AppendLine("    <ImplicitUsings>enable</ImplicitUsings>");
        builder.AppendLine("    <DefaultItemExcludes>$(DefaultItemExcludes);**/App_Data/**</DefaultItemExcludes>");
        builder.AppendLine("  </PropertyGroup>");

        if (options.Features.Contains(Feature.Format))
        {
            builder.AppendLine();
            builder.AppendLine("  <PropertyGroup>");
            builder.AppendLine("    <EnableNETAnalyzers>true</EnableNETAnalyzers>");
            builder.AppendLine("    <AnalysisLevel>latest</AnalysisLevel>");
            builder.AppendLine("    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>");
            builder.AppendLine("  </PropertyGroup>");
        }

        builder.AppendLine();
        builder.AppendLine("</Project>");
        return builder.ToString();
    }

    private static string PackagesProps(GenerationOptions options, string ef)
    {
        var builder = new StringBuilder();
        builder.AppendLine("<Project>");
        builder.AppendLine();
        builder.AppendLine("  <PropertyGroup>");
        builder.AppendLine("    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>");
        builder.AppendLine("    <CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>");
        builder.AppendLine("  </PropertyGroup>");

        if (options.Preset != Preset.Plain)
        {
            builder.AppendLine();
            builder.AppendLine("  <ItemGroup>");
            builder.AppendLine($"    <PackageVersion Include=\"Edi.Captcha\" Version=\"{PackageVersions.EdiCaptcha}\" />");
            builder.AppendLine($"    <PackageVersion Include=\"Microsoft.AspNetCore.Identity.EntityFrameworkCore\" Version=\"{ef}\" />");
            builder.AppendLine($"    <PackageVersion Include=\"Microsoft.EntityFrameworkCore.Sqlite\" Version=\"{ef}\" />");
            builder.AppendLine($"    <PackageVersion Include=\"Microsoft.EntityFrameworkCore.Design\" Version=\"{ef}\" />");

            if (options.Features.Contains(Feature.Tests))
            {
                builder.AppendLine($"    <PackageVersion Include=\"Microsoft.AspNetCore.Mvc.Testing\" Version=\"{PackageVersions.AspNetCoreTesting(options.Framework)}\" />");
                builder.AppendLine($"    <PackageVersion Include=\"Microsoft.NET.Test.Sdk\" Version=\"{PackageVersions.TestSdk}\" />");
                builder.AppendLine($"    <PackageVersion Include=\"xunit\" Version=\"{PackageVersions.Xunit}\" />");
                builder.AppendLine($"    <PackageVersion Include=\"xunit.runner.visualstudio\" Version=\"{PackageVersions.XunitRunner}\" />");
            }

            builder.AppendLine("  </ItemGroup>");
        }

        builder.AppendLine();
        builder.AppendLine("</Project>");
        return builder.ToString();
    }

    private static string GlobalJson(GenerationOptions options) =>
        $$"""
        {
          "sdk": {
            "version": "{{options.Framework.Major()}}.0.100",
            "rollForward": "latestMajor",
            "allowPrerelease": false
          }
        }

        """;

    private static string DotnetTools(string ef) =>
        $$"""
        {
          "version": 1,
          "isRoot": true,
          "tools": {
            "dotnet-ef": {
              "version": "{{ef}}",
              "commands": [
                "dotnet-ef"
              ],
              "rollForward": false
            }
          }
        }

        """;
}
