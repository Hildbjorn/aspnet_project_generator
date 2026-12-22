using Edi.Captcha;

namespace __ROOT_NAMESPACE__.Services;

public sealed record CaptchaImage(byte[] Bytes, string Token);

public interface ICaptchaService
{
    CaptchaImage Create();

    bool Validate(string? code, string? token);
}

/// <summary>Stateless-капча: код зашифрован в токене, серверное состояние не нужно.</summary>
public sealed class CaptchaService(IStatelessCaptcha captcha) : ICaptchaService
{
    public const string CookieName = "apg_captcha";

    public CaptchaImage Create()
    {
        var result = captcha.GenerateCaptcha(120, 40);
        return new CaptchaImage(result.ImageBytes, result.Token);
    }

    public bool Validate(string? code, string? token) =>
        !string.IsNullOrWhiteSpace(code)
        && !string.IsNullOrWhiteSpace(token)
        && captcha.Validate(code, token);

    /// <summary>Проверяет код из формы против токена в cookie, которую поставил <c>/captcha-image</c>.</summary>
    public static bool ValidateRequest(HttpRequest request, ICaptchaService captcha, string? code) =>
        captcha.Validate(code, request.Cookies[CookieName]);

    /// <summary>Убирает использованный токен, чтобы капча не переиспользовалась.</summary>
    public static void ClearCookie(HttpResponse response) => response.Cookies.Delete(CookieName);
}
