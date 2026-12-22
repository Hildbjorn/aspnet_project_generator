namespace Apg.Generation;

public enum MarkerSyntax
{
    /// <summary>Файл не поддерживает маркеры (JSON).</summary>
    None,

    /// <summary><c>// # feature:api</c> — C#, JS, SCSS.</summary>
    LineComment,

    /// <summary><c>&lt;!-- # feature:api --&gt;</c> — Razor, XML, csproj, Markdown.</summary>
    HtmlComment,

    /// <summary><c># feature:api</c> — README-подобные и .gitignore/editorconfig.</summary>
    HashComment,
}

/// <summary>Правила «текстовый ли файл» и какой синтаксис маркеров в нём допустим.</summary>
public static class TextFileRules
{
    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".cs", ".cshtml", ".razor", ".csproj", ".props", ".targets",
        ".json", ".md", ".txt", ".xml", ".config", ".yml", ".yaml",
        ".css", ".scss", ".js", ".mjs", ".html", ".sln",
    };

    private static readonly HashSet<string> TextFileNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ".gitignore", ".gitattributes", ".editorconfig", "Dockerfile",
    };

    public static bool IsText(string path)
    {
        var fileName = Path.GetFileName(path);
        if (TextFileNames.Contains(fileName))
        {
            return true;
        }

        return TextExtensions.Contains(Path.GetExtension(path));
    }

    public static MarkerSyntax MarkerSyntaxFor(string path) =>
        Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".json" => MarkerSyntax.None,
            ".cs" or ".scss" or ".js" or ".mjs" => MarkerSyntax.LineComment,
            ".cshtml" or ".razor" or ".csproj" or ".props" or ".targets"
                or ".xml" or ".md" or ".html" or ".config" => MarkerSyntax.HtmlComment,
            ".gitignore" or ".gitattributes" or ".editorconfig" or ".txt" => MarkerSyntax.HashComment,
            _ => TextFileNames.Contains(Path.GetFileName(path)) ? MarkerSyntax.HashComment : MarkerSyntax.None,
        };
}
