using Apg.Generation;
using Apg.Model;

namespace Apg.Tests;

public class ProjectComposerTests
{
    private static readonly ScaffoldPackage Package = ScaffoldPackage.LoadEmbedded();

    private static GenerationOptions Options(
        Preset preset,
        AuthMode auth = AuthMode.Custom,
        FrameworkChoice framework = FrameworkChoice.Net10,
        bool noGlobalJson = false,
        IReadOnlySet<Feature>? features = null) =>
        new()
        {
            Name = "MyShop",
            SiteName = "My Shop",
            TargetDirectory = Path.Combine(Path.GetTempPath(), "apg-tests", "compose"),
            Preset = preset,
            Features = features ?? Presets.FeaturesOf(preset),
            Auth = preset == Preset.Plain ? null : auth,
            Framework = framework,
            Port = 8000,
            RunServer = false,
            OpenBrowser = false,
            PlainOutput = false,
            Verbose = false,
            NoGlobalJson = noGlobalJson,
            CreateAdmin = false,
            Warnings = [],
        };

    private static ComposedProject Compose(GenerationOptions options) =>
        new ProjectComposer(Package).Compose(options);

    private static string Text(ComposedProject project, string path) =>
        System.Text.Encoding.UTF8.GetString(
            project.Files.Single(file => file.RelativePath == path).Content);

    private static bool Has(ComposedProject project, string path) =>
        project.Files.Any(file => file.RelativePath == path);

    /// <summary>Проверяет, что в миграции объявлена колонка с точным именем.</summary>
    private static bool HasColumn(string migration, string name) =>
        migration
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n')
            .Any(line => line.TrimStart().StartsWith(name + " = table.Column", StringComparison.Ordinal));

    [Fact]
    public void Plain_has_no_ef_identity_or_static_files()
    {
        var project = Compose(Options(Preset.Plain));

        Assert.True(project.IsPlain);
        Assert.True(Has(project, "src/MyShop/MyShop.csproj"));
        Assert.True(Has(project, "src/MyShop/Program.cs"));
        Assert.True(Has(project, "README.md"));
        Assert.True(Has(project, ".gitignore"));
        Assert.True(Has(project, "Directory.Build.props"));
        Assert.True(Has(project, "Directory.Packages.props"));
        Assert.False(Has(project, "src/MyShop/Data/AppDbContext.cs"));
        Assert.False(Has(project, "src/MyShop/Data/ApplicationUser.cs"));
        Assert.False(Has(project, "src/MyShop/Pages/Index.cshtml"));
        Assert.DoesNotContain(project.Files, file => file.RelativePath.Contains("/wwwroot/"));
        Assert.False(Has(project, ".config/dotnet-tools.json"));
    }

    [Fact]
    public void Plain_csproj_has_no_package_references()
    {
        var project = Compose(Options(Preset.Plain));
        var csproj = Text(project, "src/MyShop/MyShop.csproj");

        Assert.DoesNotContain("PackageReference", csproj);
    }

    [Fact]
    public void Minimal_has_auth_but_no_features()
    {
        var project = Compose(Options(Preset.Minimal));

        Assert.False(project.IsPlain);
        Assert.True(Has(project, "src/MyShop/Data/AppDbContext.cs"));
        Assert.True(Has(project, "src/MyShop/Data/ApplicationUser.cs"));
        Assert.True(Has(project, "src/MyShop/Data/Migrations/20260101000000_InitialCreate.cs"));
        Assert.True(Has(project, "src/MyShop/Data/Migrations/AppDbContextModelSnapshot.cs"));
        Assert.True(Has(project, "src/MyShop/Pages/Index.cshtml"));
        Assert.True(Has(project, "src/MyShop/wwwroot/css/main.css"));
        Assert.True(Has(project, "src/MyShop/wwwroot/lib/htmx/htmx.min.js"));
        Assert.False(Has(project, "src/MyShop/Endpoints/ApiEndpoints.cs"));
        Assert.False(Has(project, "src/MyShop/wwwroot/css/chartjs.css"));
        Assert.False(Has(project, "src/MyShop.Tests/MyShop.Tests.csproj"));
        Assert.False(Has(project, ".editorconfig"));
        Assert.True(Has(project, ".config/dotnet-tools.json"));
        Assert.True(Has(project, "global.json"));
    }

    [Fact]
    public void Full_includes_all_features()
    {
        var project = Compose(Options(Preset.Full));

        Assert.True(Has(project, "src/MyShop/Endpoints/ApiEndpoints.cs"));
        Assert.True(Has(project, "src/MyShop/wwwroot/lib/chartjs/chart.umd.min.js"));
        Assert.True(Has(project, "src/MyShop/wwwroot/css/chartjs.css"));
        Assert.True(Has(project, "src/MyShop/wwwroot/js/chartjs-init.js"));
        Assert.True(Has(project, "src/MyShop.Tests/MyShop.Tests.csproj"));
        Assert.True(Has(project, "src/MyShop.Tests/SmokeTests.cs"));
        Assert.True(Has(project, ".editorconfig"));
        Assert.True(project.HasTests);
    }

    [Fact]
    public void Composition_leaves_no_markers_or_placeholders()
    {
        var project = Compose(Options(Preset.Full, AuthMode.Identity));

        foreach (var file in project.Files.Where(file => file.IsText))
        {
            var text = System.Text.Encoding.UTF8.GetString(file.Content);

            Assert.False(FeatureMarkers.ContainsMarker(text), file.RelativePath);
            Assert.DoesNotContain("__PROJECT_NAME__", text);
            Assert.DoesNotContain("__ROOT_NAMESPACE__", text);
            Assert.DoesNotContain("__SITE_NAME__", text);
            Assert.DoesNotContain("__USER_SECRETS_ID__", text);
        }

        Assert.DoesNotContain(project.Files, file => file.RelativePath.Contains("__"));
    }

    [Fact]
    public void Json_files_are_valid()
    {
        var project = Compose(Options(Preset.Full));

        foreach (var file in project.Files.Where(
                     file => file.RelativePath.EndsWith(".json", StringComparison.OrdinalIgnoreCase)))
        {
            var text = System.Text.Encoding.UTF8.GetString(file.Content);
            using var document = System.Text.Json.JsonDocument.Parse(text);
            Assert.Equal(System.Text.Json.JsonValueKind.Object, document.RootElement.ValueKind);
        }
    }

    [Fact]
    public void Global_json_can_be_disabled()
    {
        var project = Compose(Options(Preset.Minimal, noGlobalJson: true));

        Assert.False(Has(project, "global.json"));
    }

    [Fact]
    public void Target_framework_and_package_versions_follow_net11()
    {
        var project = Compose(Options(Preset.Full, framework: FrameworkChoice.Net11));

        var buildProps = Text(project, "Directory.Build.props");
        var packages = Text(project, "Directory.Packages.props");
        var globalJson = Text(project, "global.json");

        Assert.Contains("<TargetFramework>net11.0</TargetFramework>", buildProps);
        Assert.Contains("\"version\": \"11.0.100\"", globalJson);
        Assert.Contains("Include=\"Microsoft.EntityFrameworkCore.Sqlite\" Version=\"11.0.1\"", packages);
        Assert.Contains("Include=\"Microsoft.AspNetCore.Identity.EntityFrameworkCore\" Version=\"11.0.1\"", packages);
        Assert.Contains("Include=\"Microsoft.AspNetCore.Mvc.Testing\" Version=\"11.0.1\"", packages);
    }

    [Fact]
    public void Identity_and_custom_users_differ()
    {
        var identity = Compose(Options(Preset.Minimal, AuthMode.Identity));
        var custom = Compose(Options(Preset.Minimal, AuthMode.Custom));

        Assert.Contains("IdentityDbContext<ApplicationUser>", Text(identity, "src/MyShop/Data/AppDbContext.cs"));
        Assert.Contains(
            "IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>",
            Text(custom, "src/MyShop/Data/AppDbContext.cs"));

        Assert.Contains(": IdentityUser", Text(identity, "src/MyShop/Data/ApplicationUser.cs"));
        Assert.Contains(": IdentityUser<Guid>", Text(custom, "src/MyShop/Data/ApplicationUser.cs"));
        Assert.Contains("DisplayName", Text(custom, "src/MyShop/Data/ApplicationUser.cs"));
    }

    [Fact]
    public void Migrations_follow_auth_mode()
    {
        const string migration = "src/MyShop/Data/Migrations/20260101000000_InitialCreate.cs";
        const string snapshot = "src/MyShop/Data/Migrations/AppDbContextModelSnapshot.cs";

        var identityProject = Compose(Options(Preset.Minimal, AuthMode.Identity));
        var customProject = Compose(Options(Preset.Minimal, AuthMode.Custom));
        var identity = Text(identityProject, migration);
        var custom = Text(customProject, migration);

        Assert.Contains("FirstName", identity);
        Assert.False(HasColumn(identity, "DisplayName"));
        Assert.DoesNotContain("table.Column<Guid>", identity);

        Assert.True(HasColumn(custom, "DisplayName"));
        Assert.Contains("table.Column<Guid>(type: \"TEXT\", nullable: false)", custom);
        Assert.DoesNotContain("FirstName", custom);

        Assert.Contains(
            "modelBuilder.Entity(\"Microsoft.AspNetCore.Identity.IdentityRole\"",
            Text(identityProject, snapshot));
        Assert.Contains(
            "modelBuilder.Entity(\"Microsoft.AspNetCore.Identity.IdentityRole<System.Guid>\"",
            Text(customProject, snapshot));

        Assert.False(Has(Compose(Options(Preset.Plain)), migration));
    }

    [Fact]
    public void Account_pages_follow_auth_mode()
    {
        var identity = Compose(Options(Preset.Minimal, AuthMode.Identity));
        var custom = Compose(Options(Preset.Minimal, AuthMode.Custom));

        string[] pages =
        [
            "Login", "Signup", "Logout", "Profile", "Users",
            "PasswordReset", "PasswordResetConfirm", "ConfirmEmail", "AccessDenied",
        ];

        foreach (var page in pages)
        {
            Assert.True(Has(identity, $"src/MyShop/Pages/Account/{page}.cshtml"), $"identity: {page}");
            Assert.True(Has(custom, $"src/MyShop/Pages/Account/{page}.cshtml"), $"custom: {page}");
        }

        // Вход: логин в identity, e-mail в custom.
        Assert.Contains("FindByNameAsync", Text(identity, "src/MyShop/Pages/Account/Login.cshtml.cs"));
        Assert.Contains("FindByEmailAsync", Text(custom, "src/MyShop/Pages/Account/Login.cshtml.cs"));

        // Аватар есть только в custom и лежит вне wwwroot.
        Assert.True(Has(custom, "src/MyShop/Endpoints/AvatarEndpoints.cs"));
        Assert.False(Has(identity, "src/MyShop/Endpoints/AvatarEndpoints.cs"));
        Assert.Contains("App_Data", Text(custom, "src/MyShop/Endpoints/AvatarEndpoints.cs"));
        Assert.Contains("App_Data", Text(custom, "src/MyShop/Pages/Account/Profile.cshtml.cs"));

        // Капча — только на регистрации: остальные страницы её не упоминают.
        Assert.Contains("Input.Captcha", Text(custom, "src/MyShop/Pages/Account/Signup.cshtml.cs"));
        Assert.DoesNotContain("ICaptchaService", Text(custom, "src/MyShop/Pages/Account/Login.cshtml.cs"));
    }

    [Fact]
    public void Tests_feature_covers_auth_scenarios()
    {
        var project = Compose(
            Options(Preset.Minimal, AuthMode.Custom, features: new HashSet<Feature> { Feature.Tests }));

        Assert.True(Has(project, "src/MyShop.Tests/AccountTests.cs"));
        Assert.True(Has(project, "src/MyShop.Tests/Support/TestAppFactory.cs"));
        Assert.True(Has(project, "src/MyShop.Tests/Support/FakeCaptchaService.cs"));

        var accountTests = Text(project, "src/MyShop.Tests/AccountTests.cs");
        Assert.Contains("Input.Captcha", accountTests);
        Assert.Contains("/account/access-denied", accountTests);
        Assert.Contains("/account/confirm-email", accountTests);

        // API-сценарии появятся только вместе с фичей api.
        Assert.DoesNotContain("api/health", Text(project, "src/MyShop.Tests/ApiTests.cs"));
    }

    [Fact]
    public void Tests_follow_enabled_features()
    {
        var full = Compose(Options(Preset.Full));

        Assert.Contains("chartjs-speed", Text(full, "src/MyShop.Tests/SmokeTests.cs"));
        Assert.Contains("api/health", Text(full, "src/MyShop.Tests/ApiTests.cs"));

        // Без фичи chartjs тест графиков не попадает в набор.
        var testsOnly = Compose(
            Options(Preset.Minimal, features: new HashSet<Feature> { Feature.Tests }));

        Assert.DoesNotContain("chartjs", Text(testsOnly, "src/MyShop.Tests/SmokeTests.cs"));
    }

    [Fact]
    public void Tests_project_uses_project_reference_and_no_versions()
    {
        var project = Compose(Options(Preset.Full));
        var csproj = Text(project, "src/MyShop.Tests/MyShop.Tests.csproj");

        Assert.Contains("<ProjectReference Include=\"..\\MyShop\\MyShop.csproj\" />", csproj);
        Assert.DoesNotContain("Version=", csproj);
    }

    [Fact]
    public void Output_paths_use_project_name()
    {
        var project = Compose(Options(Preset.Minimal));

        Assert.Equal("src/MyShop/MyShop.csproj", project.ProjectFileRelativePath);
        Assert.Equal("src/MyShop.Tests/MyShop.Tests.csproj", project.TestProjectFileRelativePath);
        Assert.Equal("MyShop.sln", project.SolutionFileName);
    }
}
