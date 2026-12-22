namespace Apg.Model;

public enum AuthMode
{
    Identity,
    Custom,
}

public static class AuthModes
{
    public const AuthMode Default = AuthMode.Custom;

    /// <summary>Порядок в промпте (как в референсе).</summary>
    public static readonly IReadOnlyList<AuthMode> Order =
    [
        AuthMode.Identity,
        AuthMode.Custom,
    ];

    public static string Id(this AuthMode mode) => mode switch
    {
        AuthMode.Identity => "identity",
        AuthMode.Custom => "custom",
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
    };

    public static bool TryParse(string value, out AuthMode mode)
    {
        foreach (var candidate in Order)
        {
            if (string.Equals(candidate.Id(), value, StringComparison.OrdinalIgnoreCase))
            {
                mode = candidate;
                return true;
            }
        }

        mode = default;
        return false;
    }

    public static string AllowedValues => string.Join(", ", Order.Select(m => m.Id()));
}
