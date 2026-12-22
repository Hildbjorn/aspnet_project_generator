using Apg.Cli;
using Apg.Model;
using Apg.Tests.Support;

namespace Apg.Tests;

public class OptionsResolverTests
{
    [Fact]
    public void Defaults_resolve_to_standard_custom_net10()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(), Context(dir));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        var options = result.Options!;

        Assert.Equal("MyShop", options.Name);
        Assert.Equal("My Shop", options.SiteName);
        Assert.Equal(Preset.Standard, options.Preset);
        Assert.Equal([Feature.Api], options.Features.Order());
        Assert.Equal(AuthMode.Custom, options.Auth);
        Assert.Equal(FrameworkChoice.Net10, options.Framework);
        Assert.Equal("net10.0", options.Tfm);
        Assert.Equal(8000, options.Port);
        Assert.True(options.RunServer);
        Assert.True(options.OpenBrowser);
        Assert.True(options.CreateAdmin);
        Assert.Equal("admin@example.com", options.AdminEmail);
        Assert.Equal("Str0ng!Pass", options.AdminPassword);
        Assert.Null(options.AdminUsername);
        Assert.Empty(options.Warnings);
    }

    [Fact]
    public void Plain_has_no_auth_and_no_admin()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(preset: Preset.Plain), Context(dir));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Null(result.Options!.Auth);
        Assert.False(result.Options.CreateAdmin);
        Assert.Empty(result.Options.Features);
        Assert.Null(result.Options.AdminPassword);
    }

    [Fact]
    public void Plain_rejects_enabled_features()
    {
        using var dir = new TempDirectory();
        var features = new Dictionary<Feature, bool> { [Feature.Api] = true };

        var result = OptionsResolver.Resolve(Options(preset: Preset.Plain, features: features), Context(dir));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("plain"));
    }

    [Fact]
    public void Plain_allows_disabling_features()
    {
        using var dir = new TempDirectory();
        var features = new Dictionary<Feature, bool> { [Feature.Api] = false };

        var result = OptionsResolver.Resolve(Options(preset: Preset.Plain, features: features), Context(dir));

        Assert.True(result.Success, string.Join("; ", result.Errors));
    }

    [Fact]
    public void Plain_warns_that_auth_is_ignored()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(
            Options(preset: Preset.Plain, auth: AuthMode.Identity),
            Context(dir));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Null(result.Options!.Auth);
        Assert.Contains(result.Options.Warnings, w => w.Contains("авторизацию"));
    }

    [Fact]
    public void Plain_ignores_admin_flags_with_warning()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(
            Options(preset: Preset.Plain, adminEmail: "admin@example.com"),
            Context(dir));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.False(result.Options!.CreateAdmin);
        Assert.Contains(result.Options.Warnings, w => w.Contains("администратора"));
    }

    [Fact]
    public void Full_preset_has_all_features()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(preset: Preset.Full), Context(dir));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal(Features.Order, result.Options!.Features.Order());
    }

    [Fact]
    public void Feature_override_removes_api_from_standard()
    {
        using var dir = new TempDirectory();
        var features = new Dictionary<Feature, bool> { [Feature.Api] = false };

        var result = OptionsResolver.Resolve(Options(features: features), Context(dir));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Empty(result.Options!.Features);
    }

    [Fact]
    public void Missing_password_in_non_interactive_mode_fails()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(), Context(dir, password: null));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("APG_ADMIN_PASSWORD"));
    }

    [Fact]
    public void No_admin_skips_credentials()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(noAdmin: true), Context(dir, password: null, email: null));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.False(result.Options!.CreateAdmin);
        Assert.Null(result.Options.AdminEmail);
    }

    [Fact]
    public void Weak_password_is_rejected()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(), Context(dir, password: "weak"));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("политике"));
    }

    [Fact]
    public void Invalid_admin_email_is_rejected()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(), Context(dir, email: "not-an-email"));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("e-mail"));
    }

    [Fact]
    public void Missing_admin_email_fails()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(), Context(dir, email: null));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("--admin-email"));
    }

    [Fact]
    public void Identity_auth_uses_default_username()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(auth: AuthMode.Identity), Context(dir));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal("admin", result.Options!.AdminUsername);
    }

    [Fact]
    public void Identity_auth_uses_env_username()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(
            Options(auth: AuthMode.Identity),
            Context(dir, username: "boss"));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal("boss", result.Options!.AdminUsername);
    }

    [Fact]
    public void Invalid_username_is_rejected()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(
            Options(auth: AuthMode.Identity),
            Context(dir, username: "a"));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("Username"));
    }

    [Fact]
    public void Requested_framework_must_be_installed()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(
            Options(framework: FrameworkChoice.Net11),
            Context(dir, sdks: [10]));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("не установлен"));
    }

    [Fact]
    public void Legacy_framework_is_allowed_with_warning()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(
            Options(framework: FrameworkChoice.Net8),
            Context(dir, sdks: [8]));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal("net8.0", result.Options!.Tfm);
        Assert.Contains(result.Options.Warnings, w => w.Contains("EOL"));
    }

    [Fact]
    public void Only_legacy_sdks_require_explicit_framework()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(), Context(dir, sdks: [9]));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("8/9"));
    }

    [Fact]
    public void Missing_sdk_fails_with_hint()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(), Context(dir, sdks: []));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("SDK"));
    }

    [Fact]
    public void Multiple_sdks_default_to_net10()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(), Context(dir, sdks: [9, 10, 11]));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal(FrameworkChoice.Net10, result.Options!.Framework);
    }

    [Fact]
    public void Net11_only_defaults_to_net11()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(), Context(dir, sdks: [11]));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal(FrameworkChoice.Net11, result.Options!.Framework);
    }

    [Fact]
    public void Existing_src_directory_is_rejected()
    {
        using var dir = new TempDirectory();
        Directory.CreateDirectory(Path.Combine(dir.Path, "src"));

        var result = OptionsResolver.Resolve(Options(), Context(dir));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("src/"));
    }

    [Fact]
    public void Name_is_derived_from_directory_with_transliteration()
    {
        using var dir = new TempDirectory("Мой магазин");

        var result = OptionsResolver.Resolve(Options(name: null), Context(dir));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal("MoyMagazin", result.Options!.Name);
        Assert.Equal("Moy Magazin", result.Options.SiteName);
    }

    [Fact]
    public void Explicit_invalid_name_is_rejected()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(name: "My-Shop"), Context(dir));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("C#-идентификатор"));
    }

    [Fact]
    public void Explicit_reserved_name_is_rejected()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(name: "Data"), Context(dir));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("зарезервировано"));
    }

    [Fact]
    public void Invalid_port_is_rejected()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(Options(port: 0), Context(dir));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("Порт"));
    }

    [Fact]
    public void Interactive_manual_composition_asks_auth_and_features()
    {
        using var dir = new TempDirectory();
        var prompt = new FakePrompt()
            .WithText("ShopPro")
            .WithChoice(5, 0)
            .WithAnswer(true, false, true, false);

        var result = OptionsResolver.Resolve(
            Options(name: null),
            Context(dir, interactive: true, prompt: prompt));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        var options = result.Options!;
        Assert.Null(options.Preset);
        Assert.Equal([Feature.Api, Feature.Tests], options.Features.Order());
        Assert.Equal(AuthMode.Identity, options.Auth);
        Assert.Equal("ShopPro", options.Name);
        Assert.Equal("admin", options.AdminUsername);
    }

    [Fact]
    public void Interactive_name_prompt_is_used()
    {
        using var dir = new TempDirectory();
        var prompt = new FakePrompt().WithText("ShopPro");

        var result = OptionsResolver.Resolve(
            Options(name: null, preset: Preset.Minimal),
            Context(dir, interactive: true, prompt: prompt));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal("ShopPro", result.Options!.Name);
    }

    [Fact]
    public void Interactive_framework_prompt_is_used()
    {
        using var dir = new TempDirectory();
        var prompt = new FakePrompt().WithChoice(1);

        var result = OptionsResolver.Resolve(
            Options(preset: Preset.Minimal),
            Context(dir, sdks: [10, 11], interactive: true, prompt: prompt));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal(FrameworkChoice.Net11, result.Options!.Framework);
    }

    [Fact]
    public void Non_empty_working_directory_fails_without_target()
    {
        using var dir = new TempDirectory();
        File.WriteAllText(Path.Combine(dir.Path, "apg.exe"), string.Empty);

        var result = OptionsResolver.Resolve(Options(), Context(dir));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("не пуст"));
    }

    [Fact]
    public void Non_empty_explicit_target_fails_before_questions()
    {
        using var dir = new TempDirectory();
        File.WriteAllText(Path.Combine(dir.Path, "keep.txt"), "x");

        // FakePrompt без заготовленных ответов бросит исключение, если мастер
        // всё-таки начнёт спрашивать пароль или пресет.
        var result = OptionsResolver.Resolve(
            Options(target: dir.Path),
            Context(dir, interactive: true, prompt: new FakePrompt()));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("не пуст"));
    }

    [Fact]
    public void Dry_run_allows_non_empty_working_directory()
    {
        using var dir = new TempDirectory();
        File.WriteAllText(Path.Combine(dir.Path, "apg.exe"), string.Empty);

        var result = OptionsResolver.Resolve(
            Options(),
            Context(dir, allowNonEmptyTarget: true));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal(dir.Path, result.Options!.TargetDirectory);
    }

    [Fact]
    public void Interactive_master_suggests_subfolder_for_busy_directory()
    {
        using var dir = new TempDirectory();
        File.WriteAllText(Path.Combine(dir.Path, "apg.exe"), string.Empty);
        var subfolder = Path.Combine(dir.Path, "MyShop");
        var prompt = new FakePrompt().WithText(subfolder);

        var result = OptionsResolver.Resolve(
            Options(preset: Preset.Standard),
            Context(dir, interactive: true, prompt: prompt));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal(subfolder, result.Options!.TargetDirectory);
    }

    [Fact]
    public void Interactive_master_repeats_target_question_after_busy_choice()
    {
        using var dir = new TempDirectory();
        File.WriteAllText(Path.Combine(dir.Path, "apg.exe"), string.Empty);
        var busy = Path.Combine(dir.Path, "busy");
        Directory.CreateDirectory(busy);
        File.WriteAllText(Path.Combine(busy, "notes.txt"), "x");
        var free = Path.Combine(dir.Path, "MyShop");
        var prompt = new FakePrompt().WithText(busy, free);

        var result = OptionsResolver.Resolve(
            Options(preset: Preset.Standard),
            Context(dir, interactive: true, prompt: prompt));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal(free, result.Options!.TargetDirectory);
        Assert.Contains(prompt.Notifications, message => message.Contains("не пуст"));
    }

    [Fact]
    public void Interactive_master_does_not_ask_target_for_empty_directory()
    {
        using var dir = new TempDirectory();

        var result = OptionsResolver.Resolve(
            Options(preset: Preset.Standard),
            Context(dir, interactive: true, prompt: new FakePrompt()));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal(dir.Path, result.Options!.TargetDirectory);
    }

    private static CliOptions Options(
        string? name = "MyShop",
        Preset? preset = null,
        AuthMode? auth = null,
        FrameworkChoice? framework = null,
        int? port = null,
        bool noAdmin = false,
        bool noRun = false,
        bool noBrowser = false,
        bool noGlobalJson = false,
        string? adminEmail = null,
        string? adminUsername = null,
        IReadOnlyDictionary<Feature, bool>? features = null,
        string? target = null) => new()
        {
            Name = name,
            Target = target,
            Preset = preset,
            Auth = auth,
            Framework = framework,
            Port = port,
            NoAdmin = noAdmin,
            NoRunServer = noRun,
            NoBrowser = noBrowser,
            NoGlobalJson = noGlobalJson,
            AdminEmail = adminEmail,
            AdminUsername = adminUsername,
            FeatureOverrides = features ?? new Dictionary<Feature, bool>(),
        };

    private static ResolveContext Context(
        TempDirectory dir,
        int[]? sdks = null,
        bool interactive = false,
        IUserPrompt? prompt = null,
        string? password = "Str0ng!Pass",
        string? email = "admin@example.com",
        string? username = null,
        bool allowNonEmptyTarget = false) => new()
        {
            WorkingDirectory = dir.Path,
            InstalledSdkMajors = sdks ?? [10],
            Interactive = interactive,
            AllowNonEmptyTarget = allowNonEmptyTarget,
            EnvAdminEmail = email,
            EnvAdminUsername = username,
            EnvAdminPassword = password,
            Prompt = prompt ?? NullPrompt.Instance,
        };
}
