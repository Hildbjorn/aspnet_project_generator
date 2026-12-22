using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;

using __ROOT_NAMESPACE__.Data;

namespace __ROOT_NAMESPACE__.Pages.Account;

[AllowAnonymous]
public sealed class ConfirmEmailModel(
    UserManager<ApplicationUser> users,
    IWebHostEnvironment environment) : PageModel
{
    public bool HasToken { get; private set; }

    public bool Confirmed { get; private set; }

    public string Message { get; private set; } = string.Empty;

    public bool ShowDevHint => environment.IsDevelopment();

    public string ProjectName { get; } = "__PROJECT_NAME__";

    public async Task OnGetAsync(string? userId, string? token)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
        {
            Message = "Мы отправили ссылку для подтверждения адреса. Перейдите по ней из письма.";
            return;
        }

        HasToken = true;

        var user = await users.FindByIdAsync(userId);
        if (user is null)
        {
            Message = "Пользователь не найден. Возможно, аккаунт был удалён.";
            return;
        }

        if (user.EmailConfirmed)
        {
            Confirmed = true;
            Message = "Адрес уже подтверждён — можно входить.";
            return;
        }

        var result = await users.ConfirmEmailAsync(user, token);
        Confirmed = result.Succeeded;
        Message = result.Succeeded
            ? "Адрес подтверждён. Теперь можно входить."
            : string.Join(" ", result.Errors.Select(error => error.Description));
    }
}
