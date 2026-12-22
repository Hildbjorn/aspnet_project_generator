using Apg.Model;

namespace Apg.Cli;

/// <summary>Печать плана для <c>--dry-run</c>. Ничего не пишет на диск.</summary>
public static class PlanWriter
{
    public static void Write(
        GenerationOptions options,
        IReadOnlyList<Generation.ProjectFile> files,
        TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(output);

        output.WriteLine($"Проект:      {options.Name} (сайт «{options.SiteName}»)");
        output.WriteLine($"Каталог:     {options.TargetDirectory}");
        output.WriteLine($"Пресет:      {options.PresetLabel}");
        output.WriteLine($"Фичи:        {(options.Features.Count == 0 ? "нет" : Features.JoinIds(options.Features))}");
        output.WriteLine($"Авторизация: {options.Auth?.Id() ?? "нет"}");
        output.WriteLine($"TFM:         {options.Tfm}");
        output.WriteLine($"Порт:        {options.Port}");
        output.WriteLine($"Админ:       {(options.CreateAdmin ? options.AdminEmail : "не создаётся")}");
        output.WriteLine($"Сервер:      {(options.RunServer ? "запускается" : "не запускается")}, браузер: {(options.OpenBrowser ? "да" : "нет")}");

        output.WriteLine();
        output.WriteLine($"Файлы ({files.Count}, текстовых {files.Count(file => file.IsText)}):");
        foreach (var file in files)
        {
            output.WriteLine($"  {file.RelativePath}");
        }

        if (options.Warnings.Count > 0)
        {
            output.WriteLine();
            output.WriteLine("Предупреждения:");
            foreach (var warning in options.Warnings)
            {
                output.WriteLine($"  - {warning}");
            }
        }

        output.WriteLine();
        output.WriteLine("Запись не выполнялась (--dry-run).");
    }
}
