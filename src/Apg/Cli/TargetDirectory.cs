namespace Apg.Cli;

/// <summary>
/// Проверки каталога, в который пишется проект: генератор не смешивает
/// свой вывод с чужими файлами.
/// </summary>
public static class TargetDirectory
{
    public static bool IsEmpty(string path) =>
        !Directory.Exists(path) || !Directory.EnumerateFileSystemEntries(path).Any();

    /// <summary>Причина, по которой писать в каталог нельзя, или <c>null</c>.</summary>
    public static string? DescribeProblem(string path)
    {
        if (!Directory.Exists(path))
        {
            return null;
        }

        if (Directory.Exists(Path.Combine(path, "src")))
        {
            return $"Каталог уже содержит src/: {path}. Выберите другой каталог или укажите --target.";
        }

        return IsEmpty(path)
            ? null
            : $"Каталог не пуст: {path}. Генератор пишет проект только в пустой каталог. " +
              "Выберите другой каталог или укажите --target.";
    }
}
