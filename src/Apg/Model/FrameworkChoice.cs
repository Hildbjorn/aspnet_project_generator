namespace Apg.Model;

public enum FrameworkChoice
{
    Net8 = 8,
    Net9 = 9,
    Net10 = 10,
    Net11 = 11,
}

public static class Frameworks
{
    /// <summary>Пресетный TFM по умолчанию: LTS.</summary>
    public const FrameworkChoice Default = FrameworkChoice.Net10;

    /// <summary>Поддерживаемые TFM (8/9 — legacy, только по явному запросу).</summary>
    public static readonly IReadOnlyList<FrameworkChoice> Supported =
    [
        FrameworkChoice.Net10,
        FrameworkChoice.Net11,
    ];

    public static readonly IReadOnlyList<FrameworkChoice> All =
    [
        FrameworkChoice.Net8,
        FrameworkChoice.Net9,
        FrameworkChoice.Net10,
        FrameworkChoice.Net11,
    ];

    public static int Major(this FrameworkChoice framework) => (int)framework;

    public static string Tfm(this FrameworkChoice framework) => $"net{framework.Major()}.0";

    public static bool IsLegacy(this FrameworkChoice framework) =>
        framework is FrameworkChoice.Net8 or FrameworkChoice.Net9;

    public static bool TryParse(string value, out FrameworkChoice framework)
    {
        var normalized = value.Trim();
        if (normalized.StartsWith("net", StringComparison.OrdinalIgnoreCase))
        {
            normalized = normalized[3..];
        }

        if (normalized.EndsWith(".0", StringComparison.Ordinal))
        {
            normalized = normalized[..^2];
        }

        foreach (var candidate in All)
        {
            if (int.TryParse(normalized, out var major) && candidate.Major() == major)
            {
                framework = candidate;
                return true;
            }
        }

        framework = default;
        return false;
    }

    public static string AllowedValues => string.Join(", ", All.Select(f => f.Major()));
}
