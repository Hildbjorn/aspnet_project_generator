namespace Apg.Model;

/// <summary>Полностью разрешённая конфигурация генерации (после флагов, env и промптов).</summary>
public sealed record GenerationOptions
{
    public required string Name { get; init; }

    public required string SiteName { get; init; }

    public required string TargetDirectory { get; init; }

    /// <summary><c>null</c> — «свой набор» фич, выбранный вручную.</summary>
    public Preset? Preset { get; init; }

    public required IReadOnlySet<Feature> Features { get; init; }

    /// <summary><c>null</c> для <c>plain</c>: авторизации нет.</summary>
    public AuthMode? Auth { get; init; }

    public required FrameworkChoice Framework { get; init; }

    public required int Port { get; init; }

    public required bool RunServer { get; init; }

    public required bool OpenBrowser { get; init; }

    public required bool PlainOutput { get; init; }

    public required bool Verbose { get; init; }

    public required bool NoGlobalJson { get; init; }

    public required bool CreateAdmin { get; init; }

    public string? AdminEmail { get; init; }

    public string? AdminUsername { get; init; }

    public string? AdminPassword { get; init; }

    public required IReadOnlyList<string> Warnings { get; init; }

    public string Tfm => Framework.Tfm();

    public string PresetLabel => Preset?.Id() ?? "свой набор";
}
