using Apg.Model;

namespace Apg.Cli;

/// <summary>Сырые значения из командной строки. Ничего не валидирует — это делает резолвер.</summary>
public sealed class CliOptions
{
    public string? Target { get; init; }

    public string? Name { get; init; }

    public int? Port { get; init; }

    public bool NoRunServer { get; init; }

    public bool NoBrowser { get; init; }

    public bool PlainOutput { get; init; }

    public bool Verbose { get; init; }

    public Preset? Preset { get; init; }

    public AuthMode? Auth { get; init; }

    public IReadOnlyDictionary<Feature, bool> FeatureOverrides { get; init; } =
        new Dictionary<Feature, bool>();

    public FrameworkChoice? Framework { get; init; }

    public string? AdminEmail { get; init; }

    public string? AdminUsername { get; init; }

    public bool NoAdmin { get; init; }

    public bool Yes { get; init; }

    public bool NoGlobalJson { get; init; }
}

public sealed record ParseResult(
    CliOptions Options,
    IReadOnlyList<string> Errors,
    bool ShowHelp,
    bool ShowVersion,
    bool ShowSelfTest,
    bool DryRun)
{
    public bool HasErrors => Errors.Count > 0;
}
