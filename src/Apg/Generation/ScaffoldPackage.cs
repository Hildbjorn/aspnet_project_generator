using System.IO.Compression;
using System.Reflection;

namespace Apg.Generation;

/// <summary>
/// Содержимое встроенного <c>scaffold.zip</c>, прочитанное в память.
/// Все пути — относительные, с прямыми слэшами.
/// </summary>
public sealed class ScaffoldPackage
{
    public const string ResourceName = "Apg.Resources.scaffold.zip";

    private readonly Dictionary<string, byte[]> _files;

    private ScaffoldPackage(Dictionary<string, byte[]> files)
    {
        _files = files;
    }

    public IReadOnlyDictionary<string, byte[]> Files => _files;

    public static ScaffoldPackage LoadEmbedded(Assembly? assembly = null)
    {
        assembly ??= typeof(ScaffoldPackage).Assembly;
        using var stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new GenerationException($"Встроенный ресурс {ResourceName} не найден.");
        return Load(stream);
    }

    public static ScaffoldPackage Load(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);

        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name))
            {
                continue;
            }

            var path = NormalizeEntryName(entry.FullName);

            using var entryStream = entry.Open();
            using var buffer = new MemoryStream();
            entryStream.CopyTo(buffer);
            files[path] = buffer.ToArray();
        }

        if (files.Count == 0)
        {
            throw new GenerationException("scaffold.zip пуст.");
        }

        return new ScaffoldPackage(files);
    }

    public IEnumerable<KeyValuePair<string, byte[]>> Under(string prefix)
    {
        foreach (var (path, content) in _files)
        {
            if (path.StartsWith(prefix, StringComparison.Ordinal))
            {
                yield return new KeyValuePair<string, byte[]>(path[prefix.Length..], content);
            }
        }
    }

    private static string NormalizeEntryName(string name)
    {
        var path = name.Replace('\\', '/');

        while (path.StartsWith("./", StringComparison.Ordinal))
        {
            path = path[2..];
        }

        path = path.TrimStart('/');

        if (path.Length == 0)
        {
            throw new GenerationException("Пустое имя файла в scaffold.zip.");
        }

        if (path.Contains("../", StringComparison.Ordinal)
            || path.StartsWith('/')
            || path.Contains(":/", StringComparison.Ordinal))
        {
            throw new GenerationException($"Небезопасный путь в scaffold.zip: {name}");
        }

        return path;
    }
}

public sealed class GenerationException(string message) : Exception(message);
