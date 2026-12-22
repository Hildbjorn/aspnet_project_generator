using Apg.Model;

namespace Apg.Cli;

/// <summary>Строгий разбор аргументов: неизвестный флаг или отсутствие значения — ошибка (exit 2).</summary>
public static class ArgParser
{
    public static ParseResult Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var builder = new Builder();

        for (var i = 0; i < args.Count; i++)
        {
            var raw = args[i];
            var (flag, inlineValue) = SplitInline(raw);

            string? TakeValue(string name)
            {
                if (inlineValue is not null)
                {
                    return inlineValue;
                }

                if (i + 1 < args.Count && !args[i + 1].StartsWith('-'))
                {
                    return args[++i];
                }

                builder.Errors.Add($"Параметр {name} требует значения.");
                return null;
            }

            switch (flag)
            {
                case "-h":
                case "--help":
                    builder.ShowHelp = true;
                    break;

                case "--version":
                    builder.ShowVersion = true;
                    break;

                case "--self-test":
                    builder.ShowSelfTest = true;
                    break;

                case "--dry-run":
                    builder.DryRun = true;
                    break;

                case "--plain":
                case "--no-color":
                    builder.PlainOutput = true;
                    break;

                case "-v":
                case "--verbose":
                    builder.Verbose = true;
                    break;

                case "--target":
                    builder.Target = TakeValue(flag);
                    break;

                case "--name":
                    builder.Name = TakeValue(flag);
                    break;

                case "--port":
                    var portRaw = TakeValue(flag);
                    if (portRaw is null)
                    {
                        break;
                    }

                    if (!int.TryParse(portRaw, out var port) || port is < 1 or > 65535)
                    {
                        builder.Errors.Add($"Некорректный порт: {portRaw}. Допустимо 1–65535.");
                    }
                    else
                    {
                        builder.Port = port;
                    }

                    break;

                case "--preset":
                    var presetRaw = TakeValue(flag);
                    if (presetRaw is null)
                    {
                        break;
                    }

                    if (Presets.TryParse(presetRaw, out var preset))
                    {
                        builder.Preset = preset;
                    }
                    else
                    {
                        builder.Errors.Add($"Неизвестный пресет: {presetRaw}. Допустимо: {Presets.AllowedValues}.");
                    }

                    break;

                case "--auth":
                    var authRaw = TakeValue(flag);
                    if (authRaw is null)
                    {
                        break;
                    }

                    if (AuthModes.TryParse(authRaw, out var auth))
                    {
                        builder.Auth = auth;
                    }
                    else
                    {
                        builder.Errors.Add($"Неизвестный режим авторизации: {authRaw}. Допустимо: {AuthModes.AllowedValues}.");
                    }

                    break;

                case "--framework":
                    var frameworkRaw = TakeValue(flag);
                    if (frameworkRaw is null)
                    {
                        break;
                    }

                    if (Frameworks.TryParse(frameworkRaw, out var framework))
                    {
                        builder.Framework = framework;
                    }
                    else
                    {
                        builder.Errors.Add($"Неизвестный TFM: {frameworkRaw}. Допустимо: {Frameworks.AllowedValues}.");
                    }

                    break;

                case "--api":
                    builder.SetFeature(Feature.Api, true);
                    break;

                case "--no-api":
                    builder.SetFeature(Feature.Api, false);
                    break;

                case "--chartjs":
                    builder.SetFeature(Feature.Chartjs, true);
                    break;

                case "--no-chartjs":
                    builder.SetFeature(Feature.Chartjs, false);
                    break;

                case "--tests":
                    builder.SetFeature(Feature.Tests, true);
                    break;

                case "--no-tests":
                    builder.SetFeature(Feature.Tests, false);
                    break;

                case "--format":
                    builder.SetFeature(Feature.Format, true);
                    break;

                case "--no-format":
                    builder.SetFeature(Feature.Format, false);
                    break;

                case "--admin-email":
                    builder.AdminEmail = TakeValue(flag);
                    break;

                case "--admin-username":
                    builder.AdminUsername = TakeValue(flag);
                    break;

                case "--no-admin":
                    builder.NoAdmin = true;
                    break;

                case "--yes":
                    builder.Yes = true;
                    break;

                case "--no-global-json":
                    builder.NoGlobalJson = true;
                    break;

                case "--no-run":
                case "--no-runserver":
                    builder.NoRunServer = true;
                    break;

                case "--no-browser":
                    builder.NoBrowser = true;
                    break;

                default:
                    builder.Errors.Add($"Неизвестный параметр: {raw}");
                    break;
            }
        }

        return builder.Build();
    }

    private static (string Flag, string? Value) SplitInline(string raw)
    {
        if (!raw.StartsWith("--", StringComparison.Ordinal))
        {
            return (raw, null);
        }

        var equals = raw.IndexOf('=', StringComparison.Ordinal);
        return equals < 0 ? (raw, null) : (raw[..equals], raw[(equals + 1)..]);
    }

    private sealed class Builder
    {
        public List<string> Errors { get; } = [];

        public bool ShowHelp { get; set; }

        public bool ShowVersion { get; set; }

        public bool ShowSelfTest { get; set; }

        public bool DryRun { get; set; }

        public string? Target { get; set; }

        public string? Name { get; set; }

        public int? Port { get; set; }

        public bool NoRunServer { get; set; }

        public bool NoBrowser { get; set; }

        public bool PlainOutput { get; set; }

        public bool Verbose { get; set; }

        public Preset? Preset { get; set; }

        public AuthMode? Auth { get; set; }

        public FrameworkChoice? Framework { get; set; }

        public string? AdminEmail { get; set; }

        public string? AdminUsername { get; set; }

        public bool NoAdmin { get; set; }

        public bool Yes { get; set; }

        public bool NoGlobalJson { get; set; }

        private readonly Dictionary<Feature, bool> _features = [];

        public void SetFeature(Feature feature, bool enabled)
        {
            if (_features.TryGetValue(feature, out var existing) && existing != enabled)
            {
                Errors.Add($"Флаги {FlagFor(feature, true)} и {FlagFor(feature, false)} взаимоисключающие.");
                return;
            }

            _features[feature] = enabled;
        }

        public ParseResult Build() => new(
            new CliOptions
            {
                Target = Target,
                Name = Name,
                Port = Port,
                NoRunServer = NoRunServer,
                NoBrowser = NoBrowser,
                PlainOutput = PlainOutput,
                Verbose = Verbose,
                Preset = Preset,
                Auth = Auth,
                FeatureOverrides = new Dictionary<Feature, bool>(_features),
                Framework = Framework,
                AdminEmail = AdminEmail,
                AdminUsername = AdminUsername,
                NoAdmin = NoAdmin,
                Yes = Yes,
                NoGlobalJson = NoGlobalJson,
            },
            Errors,
            ShowHelp,
            ShowVersion,
            ShowSelfTest,
            DryRun);

        private static string FlagFor(Feature feature, bool enabled) =>
            "--" + (enabled ? string.Empty : "no-") + feature.Id();
    }
}
