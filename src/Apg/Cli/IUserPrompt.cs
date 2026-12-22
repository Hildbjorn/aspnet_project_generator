namespace Apg.Cli;

/// <summary>Абстракция ввода, чтобы резолвер тестировался без консоли.</summary>
public interface IUserPrompt
{
    void Notify(string message);

    string AskText(string question, string? defaultValue = null);

    string AskPassword(string question, bool confirm = false);

    bool AskYesNo(string question, bool defaultValue);

    T AskChoice<T>(string question, IReadOnlyList<T> options, Func<T, string> label, int defaultIndex);
}

/// <summary>Заглушка для нон-интерактивного режима: любой вопрос — ошибка.</summary>
public sealed class NullPrompt : IUserPrompt
{
    public static readonly NullPrompt Instance = new();

    private NullPrompt()
    {
    }

    public void Notify(string message)
    {
    }

    public string AskText(string question, string? defaultValue = null) => throw Unavailable();

    public string AskPassword(string question, bool confirm = false) => throw Unavailable();

    public bool AskYesNo(string question, bool defaultValue) => throw Unavailable();

    public T AskChoice<T>(string question, IReadOnlyList<T> options, Func<T, string> label, int defaultIndex) =>
        throw Unavailable();

    private static InvalidOperationException Unavailable() =>
        new("Интерактивный ввод недоступен: используется --yes или stdin перенаправлен.");
}
