using System.Text;
using __ROOT_NAMESPACE__.Data;
using Microsoft.AspNetCore.Identity;

namespace __ROOT_NAMESPACE__.Services;

/// <summary>
/// Пишет письма в <c>App_Data/emails/*.eml</c> вместо SMTP.
/// Путь отсчитывается от <see cref="IWebHostEnvironment.ContentRootPath"/>.
/// </summary>
public sealed class DevEmailSender(
    IWebHostEnvironment environment,
    ILogger<DevEmailSender> logger) : IEmailSender<ApplicationUser>
{
    private readonly string _emailsDirectory = Path.Combine(
        environment.ContentRootPath,
        "App_Data",
        "emails");

    public Task SendConfirmationLinkAsync(ApplicationUser user, string email, string confirmationLink) =>
        WriteAsync(email, "Подтверждение почты", $"""
            <p>Здравствуйте!</p>
            <p>Подтвердите адрес электронной почты:</p>
            <p><a href="{confirmationLink}">Подтвердить почту</a></p>
            <p>Если вы не регистрировались, просто проигнорируйте письмо.</p>
            """);

    public Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink) =>
        WriteAsync(email, "Сброс пароля", $"""
            <p>Здравствуйте!</p>
            <p>Чтобы задать новый пароль, перейдите по ссылке:</p>
            <p><a href="{resetLink}">Сбросить пароль</a></p>
            <p>Если вы не запрашивали сброс, просто проигнорируйте письмо.</p>
            """);

    public Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode) =>
        WriteAsync(email, "Код сброса пароля", $"""
            <p>Здравствуйте!</p>
            <p>Код для сброса пароля: <strong>{resetCode}</strong></p>
            <p>Если вы не запрашивали сброс, просто проигнорируйте письмо.</p>
            """);

    private async Task WriteAsync(string email, string subject, string html)
    {
        Directory.CreateDirectory(_emailsDirectory);

        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        var safeEmail = string.Concat(email.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        var path = Path.Combine(_emailsDirectory, $"{stamp}-{safeEmail}.eml");

        var message = new StringBuilder()
            .AppendLine("From: __SITE_NAME__ <no-reply@localhost>")
            .AppendLine($"To: {email}")
            .AppendLine($"Subject: {subject}")
            .AppendLine($"Date: {DateTimeOffset.Now:R}")
            .AppendLine("MIME-Version: 1.0")
            .AppendLine("Content-Type: text/html; charset=utf-8")
            .AppendLine()
            .Append(html)
            .ToString();

        await File.WriteAllTextAsync(path, message, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        logger.LogInformation("Письмо «{Subject}» для {Email}: {Path}", subject, email, path);
    }
}
