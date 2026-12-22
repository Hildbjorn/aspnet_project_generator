using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.RegularExpressions;

namespace Apg.Model;

/// <summary>Имя проекта и производное «человеческое» имя сайта.</summary>
public sealed partial record ProjectName
{
    private static readonly Dictionary<char, string> Transliteration = new()
    {
        ['а'] = "a",
        ['б'] = "b",
        ['в'] = "v",
        ['г'] = "g",
        ['д'] = "d",
        ['е'] = "e",
        ['ё'] = "e",
        ['ж'] = "zh",
        ['з'] = "z",
        ['и'] = "i",
        ['й'] = "y",
        ['к'] = "k",
        ['л'] = "l",
        ['м'] = "m",
        ['н'] = "n",
        ['о'] = "o",
        ['п'] = "p",
        ['р'] = "r",
        ['с'] = "s",
        ['т'] = "t",
        ['у'] = "u",
        ['ф'] = "f",
        ['х'] = "kh",
        ['ц'] = "ts",
        ['ч'] = "ch",
        ['ш'] = "sh",
        ['щ'] = "shch",
        ['ъ'] = string.Empty,
        ['ы'] = "y",
        ['ь'] = string.Empty,
        ['э'] = "e",
        ['ю'] = "yu",
        ['я'] = "ya",
    };

    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
        "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else",
        "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for",
        "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
        "long", "namespace", "new", "null", "object", "operator", "out", "override", "params",
        "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
        "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true",
        "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual",
        "void", "volatile", "while",
    };

    /// <summary>Имена, конфликтующие с каталогами/типами генерируемого проекта.</summary>
    private static readonly string[] Reserved =
    [
        "Data", "Pages", "Services", "Endpoints", "Properties", "App_Data",
        "Shared", "Account", "wwwroot", "bin", "obj", "src", "App", "Program",
    ];

    public string Name { get; }

    public string SiteName { get; }

    private ProjectName(string name, string siteName)
    {
        Name = name;
        SiteName = siteName;
    }

    /// <summary>Транслитерация и PascalCase: «Мой магазин» → <c>MoyMagazin</c>.</summary>
    public static string Normalize(string raw)
    {
        ArgumentNullException.ThrowIfNull(raw);

        var builder = new StringBuilder(raw.Length);
        foreach (var ch in raw)
        {
            if (char.IsAsciiLetterOrDigit(ch))
            {
                builder.Append(ch);
                continue;
            }

            if (Transliteration.TryGetValue(char.ToLowerInvariant(ch), out var latin))
            {
                if (latin.Length == 0)
                {
                    continue;
                }

                builder.Append(char.IsUpper(ch)
                    ? char.ToUpperInvariant(latin[0]) + latin[1..]
                    : latin);
                continue;
            }

            builder.Append(' ');
        }

        var parts = builder
            .ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var name = string.Concat(parts.Select(Capitalize));
        if (name.Length > 0 && char.IsAsciiDigit(name[0]))
        {
            name = "App" + name;
        }

        return name;
    }

    public static string ToSiteName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var words = WordBoundary().Split(name).Where(w => w.Length > 0);
        return string.Join(' ', words);
    }

    /// <summary>Возвращает текст ошибки или <c>null</c>, если имя допустимо.</summary>
    public static string? Validate(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Имя проекта не может быть пустым.";
        }

        if (!IsIdentifier(name))
        {
            return $"«{name}» — не C#-идентификатор: нужна латиница, цифры или «_», и имя не может начинаться с цифры.";
        }

        if (Keywords.Contains(name))
        {
            return $"«{name}» — ключевое слово C#. Выберите другое имя.";
        }

        if (Reserved.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            return $"«{name}» зарезервировано генератором: конфликт с каталогами генерируемого проекта.";
        }

        return null;
    }

    public static ProjectName Create(string name)
    {
        var error = Validate(name);
        if (error is not null)
        {
            throw new ArgumentException(error, nameof(name));
        }

        return new ProjectName(name, ToSiteName(name));
    }

    public static bool TryFromDirectoryName(
        string raw,
        [NotNullWhen(true)] out ProjectName? name,
        [NotNullWhen(false)] out string? error)
    {
        var normalized = Normalize(raw);
        if (normalized.Length == 0)
        {
            name = null;
            error = $"Не удалось получить имя проекта из «{raw}». Укажите --name.";
            return false;
        }

        var validation = Validate(normalized);
        if (validation is not null)
        {
            name = null;
            error = validation + " Укажите --name.";
            return false;
        }

        name = Create(normalized);
        error = null;
        return true;
    }

    private static string Capitalize(string part) =>
        part.Length == 0 ? part : char.ToUpperInvariant(part[0]) + part[1..];

    private static bool IsIdentifier(string value)
    {
        if (value.Length == 0)
        {
            return false;
        }

        if (!(char.IsAsciiLetter(value[0]) || value[0] == '_'))
        {
            return false;
        }

        return value.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
    }

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex WordBoundary();
}
