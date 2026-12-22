namespace Apg.Diagnostics;

public sealed record SelfTestResult(bool Success, IReadOnlyList<string> Details);

/// <summary>Проверка встроенного scaffold.zip без записи на диск.</summary>
public static class ScaffoldSelfTest
{
    public const string ResourceName = "Apg.Resources.scaffold.zip";

    private static readonly string[] RequiredEntries =
    [
        "base/",
        "plain/",
        "features/api/",
        "features/chartjs/",
        "features/tests/",
        "features/format/",
        "features/auth_identity/",
        "features/auth_custom/",
        "migrations/auth_identity/",
        "migrations/auth_custom/",
    ];

    public static SelfTestResult Run()
    {
        var details = new List<string>();

        using var stream = typeof(ScaffoldSelfTest).Assembly.GetManifestResourceStream(ResourceName);
        if (stream is null)
        {
            details.Add($"ресурс {ResourceName} не найден");
            return new SelfTestResult(false, details);
        }

        using var archive = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Read);
        details.Add($"scaffold.zip: {archive.Entries.Count} записей, {stream.Length} байт");

        var names = archive.Entries.Select(e => e.FullName).ToArray();
        var missing = RequiredEntries
            .Where(required => !names.Any(name => name.StartsWith(required, StringComparison.Ordinal)))
            .ToArray();

        if (missing.Length > 0)
        {
            details.Add("отсутствуют обязательные каталоги: " + string.Join(", ", missing));
        }

        var success = missing.Length == 0;
        details.Add(success ? "состав scaffold корректен" : "состав scaffold неполный");
        return new SelfTestResult(success, details);
    }
}
