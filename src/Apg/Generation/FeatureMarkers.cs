using System.Text.RegularExpressions;

namespace Apg.Generation;

/// <summary>
/// Удаляет из текста блоки <c>feature:NAME</c> выключенных фич.
/// Строгий режим: неизвестная фича, чужое закрытие и незакрытый блок — ошибка.
/// </summary>
public static partial class FeatureMarkers
{
    public static IReadOnlySet<string> KnownFeatures { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "api", "chartjs", "tests", "format", "auth_identity", "auth_custom",
    };

    public static string Render(
        string path,
        string content,
        IReadOnlySet<string> enabled,
        IReadOnlySet<string>? known = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(enabled);

        known ??= KnownFeatures;
        var syntax = TextFileRules.MarkerSyntaxFor(path);
        var normalized = content.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

        if (syntax == MarkerSyntax.None)
        {
            if (AnyMarker().IsMatch(normalized))
            {
                throw new GenerationException(
                    $"{path}: JSON и бинарные файлы не поддерживают маркеры feature. " +
                    "Соберите условные фрагменты до записи файла.");
            }

            return normalized;
        }

        var result = new List<string>();
        var stack = new List<string>();

        foreach (var line in normalized.Split('\n'))
        {
            if (TryParseMarker(syntax, line, out var closing, out var name))
            {
                if (!known.Contains(name))
                {
                    throw new GenerationException(
                        $"{path}: неизвестная фича в маркере — «{name}». " +
                        $"Допустимо: {string.Join(", ", known.Order())}.");
                }

                if (closing)
                {
                    if (stack.Count == 0)
                    {
                        throw new GenerationException($"{path}: закрытие # /feature:{name} без открытия.");
                    }

                    if (!string.Equals(stack[^1], name, StringComparison.Ordinal))
                    {
                        throw new GenerationException(
                            $"{path}: закрытие # /feature:{name}, ожидалось # /feature:{stack[^1]}.");
                    }

                    stack.RemoveAt(stack.Count - 1);
                }
                else
                {
                    stack.Add(name);
                }

                continue;
            }

            if (stack.All(enabled.Contains))
            {
                result.Add(line);
            }
        }

        if (stack.Count > 0)
        {
            throw new GenerationException(
                $"{path}: не закрыт блок # feature:{stack[^1]}.");
        }

        return string.Join('\n', result);
    }

    /// <summary>Проверяет, что в уже собранном тексте не осталось маркеров.</summary>
    public static bool ContainsMarker(string content) => AnyMarker().IsMatch(content);

    private static bool TryParseMarker(
        MarkerSyntax syntax,
        string line,
        out bool closing,
        out string name)
    {
        var trimmed = line.Trim();
        var match = syntax switch
        {
            MarkerSyntax.LineComment => LineMarker().Match(trimmed),
            MarkerSyntax.HtmlComment => HtmlMarker().Match(trimmed),
            MarkerSyntax.HashComment => HashMarker().Match(trimmed),
            _ => Match.Empty,
        };

        if (!match.Success)
        {
            closing = false;
            name = string.Empty;
            return false;
        }

        closing = match.Groups["close"].Success;
        name = match.Groups["name"].Value;
        return true;
    }

    [GeneratedRegex(@"^(?://|#)\s*#\s*(?<close>/)?feature:(?<name>[A-Za-z0-9_-]+)\s*$")]
    private static partial Regex LineMarker();

    [GeneratedRegex(@"^<!--\s*#\s*(?<close>/)?feature:(?<name>[A-Za-z0-9_-]+)\s*-->$")]
    private static partial Regex HtmlMarker();

    [GeneratedRegex(@"^#\s*(?<close>/)?feature:(?<name>[A-Za-z0-9_-]+)\s*$")]
    private static partial Regex HashMarker();

    [GeneratedRegex(@"(?m)^\s*(?://|#|<!--)\s*#\s*/?feature:")]
    private static partial Regex AnyMarker();
}
