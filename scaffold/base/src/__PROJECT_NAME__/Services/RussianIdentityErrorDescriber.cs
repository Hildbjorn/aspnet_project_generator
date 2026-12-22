using Microsoft.AspNetCore.Identity;

namespace __ROOT_NAMESPACE__.Services;

/// <summary>
/// Русские сообщения Identity: их видят пользователи на страницах регистрации,
/// входа и сброса пароля. Тексты соответствуют <c>PasswordRules</c>.
/// </summary>
public sealed class RussianIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError() => Error(
        "Не удалось выполнить операцию. Попробуйте ещё раз.");

    public override IdentityError ConcurrencyFailure() => Error(
        "Данные уже изменились. Обновите страницу и повторите попытку.");

    public override IdentityError PasswordMismatch() => Error(
        "Неверный пароль.");

    public override IdentityError InvalidToken() => Error(
        "Ссылка недействительна или устарела.");

    public override IdentityError LoginAlreadyAssociated() => Error(
        "Этот внешний вход уже привязан к другому пользователю.");

    public override IdentityError InvalidUserName(string? userName) => Error(
        "Логин содержит недопустимые символы.");

    public override IdentityError InvalidEmail(string? email) => Error(
        "Указан некорректный e-mail.");

    public override IdentityError DuplicateUserName(string userName) => Error(
        $"Логин «{userName}» уже занят.");

    public override IdentityError DuplicateEmail(string email) => Error(
        $"Пользователь с e-mail «{email}» уже зарегистрирован.");

    public override IdentityError InvalidRoleName(string? role) => Error(
        "Недопустимое имя роли.");

    public override IdentityError DuplicateRoleName(string role) => Error(
        $"Роль «{role}» уже существует.");

    public override IdentityError UserAlreadyHasPassword() => Error(
        "У пользователя уже задан пароль.");

    public override IdentityError UserLockoutNotEnabled() => Error(
        "Для пользователя не включена блокировка.");

    public override IdentityError UserAlreadyInRole(string role) => Error(
        $"Пользователь уже состоит в роли «{role}».");

    public override IdentityError UserNotInRole(string role) => Error(
        $"Пользователь не состоит в роли «{role}».");

    public override IdentityError PasswordTooShort(int length) => Error(
        $"Пароль должен быть не короче {length} символов.");

    public override IdentityError PasswordRequiresNonAlphanumeric() => Error(
        "Пароль должен содержать хотя бы один спецсимвол.");

    public override IdentityError PasswordRequiresDigit() => Error(
        "Пароль должен содержать хотя бы одну цифру.");

    public override IdentityError PasswordRequiresLower() => Error(
        "Пароль должен содержать хотя бы одну строчную букву.");

    public override IdentityError PasswordRequiresUpper() => Error(
        "Пароль должен содержать хотя бы одну заглавную букву.");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Error(
        $"Пароль должен содержать не менее {uniqueChars} уникальных символов.");

    public override IdentityError RecoveryCodeRedemptionFailed() => Error(
        "Не удалось использовать код восстановления.");

    private static IdentityError Error(string description) => new()
    {
        Code = "Russian",
        Description = description,
    };
}
