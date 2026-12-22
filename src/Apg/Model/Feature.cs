namespace Apg.Model;

public enum Feature
{
    Api,
    Chartjs,
    Tests,
    Format,
}

public static class Features
{
    /// <summary>Порядок фич в промптах, README и плане (как в референсе).</summary>
    public static readonly IReadOnlyList<Feature> Order =
    [
        Feature.Api,
        Feature.Chartjs,
        Feature.Tests,
        Feature.Format,
    ];

    public static string Id(this Feature feature) => feature switch
    {
        Feature.Api => "api",
        Feature.Chartjs => "chartjs",
        Feature.Tests => "tests",
        Feature.Format => "format",
        _ => throw new ArgumentOutOfRangeException(nameof(feature), feature, null),
    };

    public static bool TryParse(string value, out Feature feature)
    {
        foreach (var candidate in Order)
        {
            if (string.Equals(candidate.Id(), value, StringComparison.OrdinalIgnoreCase))
            {
                feature = candidate;
                return true;
            }
        }

        feature = default;
        return false;
    }

    public static string JoinIds(IEnumerable<Feature> features) =>
        string.Join(", ", Order.Where(features.Contains).Select(f => f.Id()));
}
