namespace Apg.Cli;

/// <summary>Консольный ввод: скрытый пароль, выбор из списка, подтверждение.</summary>
public sealed class ConsolePrompt : IUserPrompt
{
    private readonly bool _plain;

    public ConsolePrompt(bool plain)
    {
        _plain = plain;
    }

    public void Notify(string message) =>
        Console.WriteLine(_plain ? message : $"\u001b[33m{message}\u001b[0m");

    public string AskText(string question, string? defaultValue = null)
    {
        while (true)
        {
            Console.Write(defaultValue is null
                ? $"{question}: "
                : $"{question} [{defaultValue}]: ");

            var input = Console.ReadLine();
            var value = string.IsNullOrWhiteSpace(input) ? defaultValue : input.Trim();
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            Notify("Значение не может быть пустым.");
        }
    }

    public string AskPassword(string question, bool confirm = false)
    {
        while (true)
        {
            var first = ReadHidden($"{question}: ");
            if (string.IsNullOrEmpty(first))
            {
                Notify("Пароль не может быть пустым.");
                continue;
            }

            if (!confirm)
            {
                return first;
            }

            var second = ReadHidden("Повторите пароль: ");
            if (!string.Equals(first, second, StringComparison.Ordinal))
            {
                Notify("Пароли не совпадают.");
                continue;
            }

            return first;
        }
    }

    public bool AskYesNo(string question, bool defaultValue)
    {
        var hint = defaultValue ? "[Y/n]" : "[y/N]";
        while (true)
        {
            Console.Write($"{question} {hint}: ");
            var input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input))
            {
                return defaultValue;
            }

            switch (input.Trim().ToLowerInvariant())
            {
                case "y":
                case "yes":
                case "д":
                case "да":
                    return true;
                case "n":
                case "no":
                case "н":
                case "нет":
                    return false;
                default:
                    Notify("Ответьте «да» или «нет».");
                    break;
            }
        }
    }

    public T AskChoice<T>(string question, IReadOnlyList<T> options, Func<T, string> label, int defaultIndex)
    {
        while (true)
        {
            Console.WriteLine($"{question}:");
            for (var i = 0; i < options.Count; i++)
            {
                var marker = i == defaultIndex ? "*" : " ";
                Console.WriteLine($"  {marker} {i + 1}) {label(options[i])}");
            }

            Console.Write($"Номер [{defaultIndex + 1}]: ");
            var input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input))
            {
                return options[defaultIndex];
            }

            if (int.TryParse(input.Trim(), out var number) && number >= 1 && number <= options.Count)
            {
                return options[number - 1];
            }

            Notify($"Введите номер от 1 до {options.Count}.");
        }
    }

    private static string ReadHidden(string prompt)
    {
        Console.Write(prompt);

        if (Console.IsInputRedirected)
        {
            return Console.ReadLine() ?? string.Empty;
        }

        var buffer = new System.Text.StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return buffer.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (buffer.Length > 0)
                {
                    buffer.Length--;
                    Console.Write("\b \b");
                }

                continue;
            }

            if (key.KeyChar == '\u0003')
            {
                throw new OperationCanceledException();
            }

            if (!char.IsControl(key.KeyChar))
            {
                buffer.Append(key.KeyChar);
                Console.Write('*');
            }
        }
    }
}
