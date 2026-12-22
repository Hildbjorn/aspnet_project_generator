using __ROOT_NAMESPACE__.Services;

namespace __ROOT_NAMESPACE__.Tests;

/// <summary>
/// Капча с фиксированным кодом: тестам не нужны картинка и распознавание.
/// Проверяется вся цепочка «cookie → форма → <c>ICaptchaService</c>».
/// </summary>
public sealed class FakeCaptchaService : ICaptchaService
{
    /// <summary>Код, который принимает фейковая капча.</summary>
    public const string Code = "1234";

    private const string Token = "test-captcha-token";

    public CaptchaImage Create() => new(TestImages.Png, Token);

    public bool Validate(string? code, string? token) =>
        string.Equals(token, Token, StringComparison.Ordinal)
        && string.Equals(code?.Trim(), Code, StringComparison.Ordinal);
}
