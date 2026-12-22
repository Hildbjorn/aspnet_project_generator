using System.Collections.Frozen;

namespace Apg.Model;

public enum Preset
{
    Plain,
    Minimal,
    Standard,
    Chartjs,
    Full,
}

public static class Presets
{
    public const Preset Default = Preset.Standard;

    /// <summary>Порядок пресетов в промпте (как в референсе).</summary>
    public static readonly IReadOnlyList<Preset> Order =
    [
        Preset.Plain,
        Preset.Minimal,
        Preset.Standard,
        Preset.Chartjs,
        Preset.Full,
    ];

    private static readonly FrozenSet<Feature> NoFeatures = FrozenSet<Feature>.Empty;

    private static readonly FrozenSet<Feature> StandardFeatures =
        new[] { Feature.Api }.ToFrozenSet();

    private static readonly FrozenSet<Feature> ChartjsFeatures =
        new[] { Feature.Api, Feature.Chartjs }.ToFrozenSet();

    private static readonly FrozenSet<Feature> FullFeatures =
        new[] { Feature.Api, Feature.Chartjs, Feature.Tests, Feature.Format }.ToFrozenSet();

    public static string Id(this Preset preset) => preset switch
    {
        Preset.Plain => "plain",
        Preset.Minimal => "minimal",
        Preset.Standard => "standard",
        Preset.Chartjs => "chartjs",
        Preset.Full => "full",
        _ => throw new ArgumentOutOfRangeException(nameof(preset), preset, null),
    };

    public static IReadOnlySet<Feature> FeaturesOf(Preset preset) => preset switch
    {
        Preset.Plain => NoFeatures,
        Preset.Minimal => NoFeatures,
        Preset.Standard => StandardFeatures,
        Preset.Chartjs => ChartjsFeatures,
        Preset.Full => FullFeatures,
        _ => throw new ArgumentOutOfRangeException(nameof(preset), preset, null),
    };

    public static bool TryParse(string value, out Preset preset)
    {
        foreach (var candidate in Order)
        {
            if (string.Equals(candidate.Id(), value, StringComparison.OrdinalIgnoreCase))
            {
                preset = candidate;
                return true;
            }
        }

        preset = default;
        return false;
    }

    public static string AllowedValues => string.Join(", ", Order.Select(p => p.Id()));
}
