namespace __ROOT_NAMESPACE__;

/// <summary>Настройки приложения из секции <c>App</c>.</summary>
public sealed class AppOptions
{
    public string SiteName { get; set; } = "__SITE_NAME__";

    public SeedAdminOptions SeedAdmin { get; set; } = new();
}

public sealed class SeedAdminOptions
{
    public string? Email { get; set; }

    public string? UserName { get; set; }

    public string? Password { get; set; }
}
