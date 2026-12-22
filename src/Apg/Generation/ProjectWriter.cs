using System.Text;

namespace Apg.Generation;

/// <summary>Пишет собранный проект на диск: UTF-8 без BOM и LF для текста.</summary>
public static class ProjectWriter
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public static IReadOnlyList<string> Write(ComposedProject project)
    {
        ArgumentNullException.ThrowIfNull(project);

        var root = Path.GetFullPath(project.TargetDirectory);
        Directory.CreateDirectory(root);

        var written = new List<string>(project.Files.Count);

        foreach (var file in project.Files)
        {
            var fullPath = Path.GetFullPath(Path.Combine(root, file.RelativePath));
            if (!fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                && !string.Equals(fullPath, root, StringComparison.Ordinal))
            {
                throw new GenerationException(
                    $"Путь выходит за пределы каталога проекта: {file.RelativePath}");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

            if (file.IsText)
            {
                var text = Encoding.UTF8.GetString(file.Content)
                    .Replace("\r\n", "\n", StringComparison.Ordinal)
                    .Replace('\r', '\n');
                File.WriteAllText(fullPath, text, Utf8NoBom);
            }
            else
            {
                File.WriteAllBytes(fullPath, file.Content);
            }

            written.Add(fullPath);
        }

        return written;
    }
}
