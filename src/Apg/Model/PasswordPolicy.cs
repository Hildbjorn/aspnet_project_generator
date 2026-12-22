namespace Apg.Model;

/// <summary>
/// Правила пароля, зеркалящие <c>PasswordOptions</c> генерируемого проекта.
/// Инструмент проверяет пароль до запуска приложения, сидер — ещё раз через <c>UserManager</c>.
/// </summary>
public static class PasswordPolicy
{
    public const int RequiredLength = 8;
    public const int RequiredUniqueChars = 1;

    public static IReadOnlyList<string> Validate(string? password)
    {
        var errors = new List<string>();

        if (string.IsNullOrEmpty(password))
        {
            errors.Add("Пароль не задан.");
            return errors;
        }

        if (password.Length < RequiredLength)
        {
            errors.Add($"Пароль должен быть не короче {RequiredLength} символов.");
        }

        if (!password.Any(char.IsDigit))
        {
            errors.Add("Пароль должен содержать хотя бы одну цифру.");
        }

        if (!password.Any(char.IsLower))
        {
            errors.Add("Пароль должен содержать хотя бы одну строчную букву.");
        }

        if (!password.Any(char.IsUpper))
        {
            errors.Add("Пароль должен содержать хотя бы одну заглавную букву.");
        }

        if (!password.Any(c => !char.IsLetterOrDigit(c)))
        {
            errors.Add("Пароль должен содержать хотя бы один спецсимвол.");
        }

        if (password.Distinct().Count() < RequiredUniqueChars)
        {
            errors.Add($"Пароль должен содержать не менее {RequiredUniqueChars} уникальных символов.");
        }

        return errors;
    }
}
