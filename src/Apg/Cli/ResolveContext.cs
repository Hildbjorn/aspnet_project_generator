namespace Apg.Cli;

/// <summary>Всё, что резолверу нужно знать об окружении (подменяется в тестах).</summary>
public sealed class ResolveContext
{
    public required string WorkingDirectory { get; init; }

    public required IReadOnlyList<int> InstalledSdkMajors { get; init; }

    public required bool Interactive { get; init; }

    public bool NoColorEnvironment { get; init; }

    /// <summary>Для <c>--dry-run</c>: не требовать пустой каталог, ведь запись не выполняется.</summary>
    public bool AllowNonEmptyTarget { get; init; }

    public string? EnvAdminEmail { get; init; }

    public string? EnvAdminUsername { get; init; }

    public string? EnvAdminPassword { get; init; }

    public IUserPrompt Prompt { get; init; } = NullPrompt.Instance;
}
