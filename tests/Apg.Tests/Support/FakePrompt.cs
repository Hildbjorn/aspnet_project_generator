using Apg.Cli;

namespace Apg.Tests.Support;

internal sealed class FakePrompt : IUserPrompt
{
    private readonly Queue<string> _texts = new();
    private readonly Queue<string> _passwords = new();
    private readonly Queue<bool> _answers = new();
    private readonly Queue<int> _choices = new();

    public List<string> Notifications { get; } = [];

    public FakePrompt WithText(params string[] values)
    {
        foreach (var value in values)
        {
            _texts.Enqueue(value);
        }

        return this;
    }

    public FakePrompt WithPassword(params string[] values)
    {
        foreach (var value in values)
        {
            _passwords.Enqueue(value);
        }

        return this;
    }

    public FakePrompt WithAnswer(params bool[] values)
    {
        foreach (var value in values)
        {
            _answers.Enqueue(value);
        }

        return this;
    }

    public FakePrompt WithChoice(params int[] indexes)
    {
        foreach (var index in indexes)
        {
            _choices.Enqueue(index);
        }

        return this;
    }

    public void Notify(string message) => Notifications.Add(message);

    public string AskText(string question, string? defaultValue = null) => Next(_texts, question);

    public string AskPassword(string question, bool confirm = false) => Next(_passwords, question);

    public bool AskYesNo(string question, bool defaultValue) => Next(_answers, question);

    public T AskChoice<T>(string question, IReadOnlyList<T> options, Func<T, string> label, int defaultIndex) =>
        options[Next(_choices, question)];

    private static T Next<T>(Queue<T> queue, string question) =>
        queue.Count > 0
            ? queue.Dequeue()
            : throw new InvalidOperationException($"Неожиданный вопрос: {question}");
}
