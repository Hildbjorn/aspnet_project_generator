using System.Net.Mail;

using Apg.Model;

namespace Apg.Cli;

public sealed record ResolveResult(GenerationOptions? Options, IReadOnlyList<string> Errors)
{
    public bool Success => Options is not null && Errors.Count == 0;

    public static ResolveResult Fail(string error) => new(null, [error]);
}

/// <summary>Сводит флаги, env и ответы мастера в <see cref="GenerationOptions"/>.</summary>
public static class OptionsResolver
{
    private const int DefaultPort = 8000;
    private const string DefaultAdminUsername = "admin";

    public static ResolveResult Resolve(CliOptions cli, ResolveContext context)
    {
        ArgumentNullException.ThrowIfNull(cli);
        ArgumentNullException.ThrowIfNull(context);

        var warnings = new List<string>();

        var target = ResolveTarget(cli, context);
        if (target.Error is { } targetError)
        {
            return ResolveResult.Fail(targetError);
        }

        var nameResult = ResolveName(cli.Name, target, context);
        if (nameResult.Project is not { } project)
        {
            return ResolveResult.Fail(nameResult.Error!);
        }

        // Текущий каталог занят (частый случай при двойном клике по apg.exe,
        // где рядом лежат сам инструмент и start.bat): в мастере предлагаем
        // подпапку с именем проекта, в CI сразу объясняем, что делать.
        if (cli.Target is null
            && !context.AllowNonEmptyTarget
            && TargetDirectory.DescribeProblem(target.FullPath) is { } targetProblem)
        {
            if (!context.Interactive)
            {
                return ResolveResult.Fail(targetProblem);
            }

            context.Prompt.Notify(targetProblem);
            target = AskTargetDirectory(target, project, context);
        }

        var composition = ResolveComposition(cli, context);
        if (composition.Error is { } compositionError)
        {
            return ResolveResult.Fail(compositionError);
        }

        warnings.AddRange(composition.Warnings);

        var frameworkResult = ResolveFramework(cli.Framework, context);
        if (frameworkResult.Framework is not { } framework)
        {
            return ResolveResult.Fail(frameworkResult.Error!);
        }

        if (frameworkResult.Warning is { } frameworkWarning)
        {
            warnings.Add(frameworkWarning);
        }

        if (cli.Port is { } requestedPort && requestedPort is < 1 or > 65535)
        {
            return ResolveResult.Fail("Порт должен быть в диапазоне 1–65535.");
        }

        var admin = ResolveAdmin(cli, composition, context, warnings);
        if (admin.Error is { } adminError)
        {
            return ResolveResult.Fail(adminError);
        }

        return new ResolveResult(
            new GenerationOptions
            {
                Name = project.Name,
                SiteName = project.SiteName,
                TargetDirectory = target.FullPath,
                Preset = composition.Preset,
                Features = composition.Features,
                Auth = composition.Auth,
                Framework = framework,
                Port = cli.Port ?? DefaultPort,
                RunServer = !cli.NoRunServer,
                OpenBrowser = !cli.NoBrowser,
                PlainOutput = cli.PlainOutput || context.NoColorEnvironment,
                Verbose = cli.Verbose,
                NoGlobalJson = cli.NoGlobalJson,
                CreateAdmin = admin.Options is not null,
                AdminEmail = admin.Options?.Email,
                AdminUsername = admin.Options?.Username,
                AdminPassword = admin.Options?.Password,
                Warnings = warnings,
            },
            []);
    }

    private static TargetResult ResolveTarget(CliOptions cli, ResolveContext context)
    {
        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(cli.Target ?? context.WorkingDirectory, context.WorkingDirectory);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return TargetResult.Fail($"Некорректный путь --target: {ex.Message}");
        }

        if (!context.AllowNonEmptyTarget && cli.Target is not null
            && TargetDirectory.DescribeProblem(fullPath) is { } problem)
        {
            // Явный --target проверяем до вопросов мастера: иначе пользователь
            // успевает ввести пароль администратора и только потом видит ошибку.
            return TargetResult.Fail(problem);
        }

        var trimmed = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var directoryName = Path.GetFileName(trimmed);
        if (string.IsNullOrEmpty(directoryName))
        {
            return TargetResult.Fail("Не удалось определить каталог проекта: укажите --target или --name.");
        }

        return new TargetResult(fullPath, directoryName, null);
    }

    /// <summary>Спрашивает каталог, пока не попадётся свободный.</summary>
    private static TargetResult AskTargetDirectory(
        TargetResult current,
        ProjectName project,
        ResolveContext context)
    {
        var suggested = Path.Combine(current.FullPath, project.Name);

        while (true)
        {
            var input = context.Prompt.AskText("Каталог проекта", suggested);

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(input, context.WorkingDirectory);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                context.Prompt.Notify($"Некорректный путь: {ex.Message}");
                continue;
            }

            if (TargetDirectory.DescribeProblem(fullPath) is { } problem)
            {
                context.Prompt.Notify(problem);
                continue;
            }

            var trimmed = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return new TargetResult(fullPath, Path.GetFileName(trimmed), null);
        }
    }

    private static NameResult ResolveName(string? explicitName, TargetResult target, ResolveContext context)
    {
        if (explicitName is not null)
        {
            var error = ProjectName.Validate(explicitName);
            return error is null
                ? new NameResult(ProjectName.Create(explicitName), null)
                : new NameResult(null, error);
        }

        if (context.Interactive)
        {
            var suggested = ProjectName.Normalize(target.DirectoryName);
            while (true)
            {
                var input = context.Prompt.AskText(
                    "Имя проекта (C#-идентификатор)",
                    string.IsNullOrEmpty(suggested) ? null : suggested);

                var error = ProjectName.Validate(input);
                if (error is null)
                {
                    return new NameResult(ProjectName.Create(input), null);
                }

                context.Prompt.Notify(error);
            }
        }

        return ProjectName.TryFromDirectoryName(target.DirectoryName, out var derived, out var deriveError)
            ? new NameResult(derived, null)
            : new NameResult(null, deriveError);
    }

    private static CompositionResult ResolveComposition(CliOptions cli, ResolveContext context)
    {
        var hasOverrides = cli.FeatureOverrides.Count > 0;

        if (cli.Preset is { } explicitPreset)
        {
            if (explicitPreset == Preset.Plain)
            {
                if (cli.FeatureOverrides.Any(entry => entry.Value))
                {
                    return CompositionResult.Fail(
                        "Пресет plain несовместим с включением фич (--api/--chartjs/--tests/--format).");
                }

                var plainWarnings = new List<string>();
                if (cli.Auth is not null)
                {
                    plainWarnings.Add("Пресет plain не поддерживает авторизацию: --auth игнорируется.");
                }

                return new CompositionResult(
                    Preset: Preset.Plain,
                    Features: Presets.FeaturesOf(Preset.Plain),
                    Auth: null,
                    Warnings: plainWarnings,
                    Error: null);
            }

            return new CompositionResult(
                Preset: explicitPreset,
                Features: ApplyOverrides(Presets.FeaturesOf(explicitPreset), cli.FeatureOverrides),
                Auth: cli.Auth ?? AuthModes.Default,
                Warnings: [],
                Error: null);
        }

        if (context.Interactive && cli.Auth is null && !hasOverrides)
        {
            var choices = Presets.Order.Select(p => new CompositionChoice(p, DescribePreset(p))).ToList();
            choices.Add(new CompositionChoice(null, "выбрать фичи вручную"));

            var defaultIndex = choices.FindIndex(c => c.Preset == Presets.Default);
            var chosen = context.Prompt.AskChoice(
                "Состав проекта",
                choices,
                c => c.Preset is null ? c.Description : $"{c.Preset.Value.Id()} — {c.Description}",
                defaultIndex < 0 ? 0 : defaultIndex);

            if (chosen.Preset is { } chosenPreset)
            {
                return new CompositionResult(
                    Preset: chosenPreset,
                    Features: Presets.FeaturesOf(chosenPreset),
                    Auth: AuthModes.Default,
                    Warnings: [],
                    Error: null);
            }

            var auth = context.Prompt.AskChoice(
                "Режим авторизации",
                AuthModes.Order,
                mode => mode.Id(),
                AuthModes.Order.ToList().IndexOf(AuthModes.Default));

            var manualFeatures = new HashSet<Feature>();
            foreach (var feature in Features.Order)
            {
                if (context.Prompt.AskYesNo($"Включить {feature.Id()}?", false))
                {
                    manualFeatures.Add(feature);
                }
            }

            return new CompositionResult(null, manualFeatures, auth, [], null);
        }

        return new CompositionResult(
            Preset: Presets.Default,
            Features: ApplyOverrides(Presets.FeaturesOf(Presets.Default), cli.FeatureOverrides),
            Auth: cli.Auth ?? AuthModes.Default,
            Warnings: [],
            Error: null);
    }

    private static FrameworkResult ResolveFramework(FrameworkChoice? requested, ResolveContext context)
    {
        var installed = context.InstalledSdkMajors.Distinct().Order().ToList();
        if (installed.Count == 0)
        {
            return FrameworkResult.Fail(
                "Не найдено ни одного .NET SDK. Установите .NET SDK 10: winget install Microsoft.DotNet.SDK.10");
        }

        if (requested is { } explicitFramework)
        {
            if (!installed.Contains(explicitFramework.Major()))
            {
                return FrameworkResult.Fail(
                    $"SDK {explicitFramework.Major()} не установлен (есть: {string.Join(", ", installed)}).");
            }

            var warning = explicitFramework.IsLegacy()
                ? $".NET {explicitFramework.Major()} не поддерживается (EOL). Используйте 10 или 11."
                : null;

            return new FrameworkResult(explicitFramework, warning, null);
        }

        var supported = Frameworks.Supported.Where(f => installed.Contains(f.Major())).ToList();
        if (supported.Count == 0)
        {
            return FrameworkResult.Fail(
                "Установлены только .NET SDK 8/9 (EOL). Установите .NET SDK 10 или укажите --framework 8/9 явно.");
        }

        if (supported.Count > 1 && context.Interactive)
        {
            var framework = context.Prompt.AskChoice(
                "Целевой TFM",
                supported,
                f => f.Tfm(),
                supported.IndexOf(Frameworks.Default) is var index && index >= 0 ? index : 0);

            return new FrameworkResult(framework, null, null);
        }

        var selected = supported.Contains(Frameworks.Default) ? Frameworks.Default : supported[^1];
        return new FrameworkResult(selected, null, null);
    }

    private static AdminResult ResolveAdmin(
        CliOptions cli,
        CompositionResult composition,
        ResolveContext context,
        List<string> warnings)
    {
        if (composition.Preset == Preset.Plain)
        {
            if (cli.AdminEmail is not null || cli.AdminUsername is not null)
            {
                warnings.Add("Пресет plain не создаёт администратора: --admin-email/--admin-username игнорируются.");
            }

            return new AdminResult(null, null);
        }

        if (cli.NoAdmin)
        {
            return new AdminResult(null, null);
        }

        var email = cli.AdminEmail ?? context.EnvAdminEmail;
        if (string.IsNullOrWhiteSpace(email) && context.Interactive)
        {
            email = context.Prompt.AskText("E-mail администратора");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return AdminResult.Fail("Укажите e-mail администратора: --admin-email или APG_ADMIN_EMAIL.");
        }

        if (!MailAddress.TryCreate(email, out _))
        {
            return AdminResult.Fail($"Некорректный e-mail администратора: {email}.");
        }

        string? username = null;
        if (composition.Auth == AuthMode.Identity)
        {
            username = cli.AdminUsername ?? context.EnvAdminUsername ?? DefaultAdminUsername;
            if (!IsValidUsername(username))
            {
                return AdminResult.Fail(
                    "Username администратора: 3–32 символа, латиница, цифры, «.», «_», «-».");
            }
        }

        var password = context.EnvAdminPassword;
        if (string.IsNullOrEmpty(password) && context.Interactive)
        {
            password = context.Prompt.AskPassword("Пароль администратора", confirm: true);
        }

        if (string.IsNullOrEmpty(password))
        {
            return AdminResult.Fail(
                "Пароль администратора не задан: используйте APG_ADMIN_PASSWORD или интерактивный ввод.");
        }

        var passwordErrors = PasswordPolicy.Validate(password);
        if (passwordErrors.Count > 0)
        {
            return AdminResult.Fail(
                "Пароль администратора не соответствует политике: " + string.Join(" ", passwordErrors));
        }

        return new AdminResult(new AdminOptions(email, username, password), null);
    }

    private static IReadOnlySet<Feature> ApplyOverrides(
        IReadOnlySet<Feature> baseFeatures,
        IReadOnlyDictionary<Feature, bool> overrides)
    {
        var result = new HashSet<Feature>(baseFeatures);
        foreach (var (feature, enabled) in overrides)
        {
            if (enabled)
            {
                result.Add(feature);
            }
            else
            {
                result.Remove(feature);
            }
        }

        return result;
    }

    private static bool IsValidUsername(string username)
    {
        if (username.Length is < 3 or > 32)
        {
            return false;
        }

        return username.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-');
    }

    private static string DescribePreset(Preset preset) => preset switch
    {
        Preset.Plain => "заглушка без EF, авторизации и статики",
        Preset.Minimal => "база: EF Core, Identity, лендинг, капча",
        Preset.Standard => "база + Minimal API",
        Preset.Chartjs => "база + API + Chart.js",
        Preset.Full => "база + API + Chart.js + xUnit + format",
        _ => string.Empty,
    };

    private sealed record CompositionChoice(Preset? Preset, string Description);

    private sealed record TargetResult(string FullPath, string DirectoryName, string? Error)
    {
        public static TargetResult Fail(string error) => new(string.Empty, string.Empty, error);
    }

    private sealed record NameResult(ProjectName? Project, string? Error);

    private sealed record CompositionResult(
        Preset? Preset,
        IReadOnlySet<Feature> Features,
        AuthMode? Auth,
        IReadOnlyList<string> Warnings,
        string? Error)
    {
        public static CompositionResult Fail(string error) =>
            new(null, new HashSet<Feature>(), null, [], error);
    }

    private sealed record FrameworkResult(FrameworkChoice? Framework, string? Warning, string? Error)
    {
        public static FrameworkResult Fail(string error) => new(null, null, error);
    }

    private sealed record AdminOptions(string Email, string? Username, string Password);

    private sealed record AdminResult(AdminOptions? Options, string? Error)
    {
        public static AdminResult Fail(string error) => new(null, error);
    }
}
