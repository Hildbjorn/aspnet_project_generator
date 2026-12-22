using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

using __ROOT_NAMESPACE__.Data;

namespace __ROOT_NAMESPACE__.Pages.Account;

[AllowAnonymous]
public sealed class PasswordResetModel(
    UserManager<ApplicationUser> users,
    IEmailSender<ApplicationUser> emailSender,
    IOptions<IdentityOptions> identityOptions) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await users.FindByEmailAsync(Input.Email);
        var requireConfirmed = identityOptions.Value.SignIn.RequireConfirmedAccount;

        if (user is not null && (!requireConfirmed || user.EmailConfirmed))
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var link = Url.Page(
                "/Account/PasswordResetConfirm",
                pageHandler: null,
                values: new { userId = user.Id, token },
                protocol: Request.Scheme)!;

            await emailSender.SendPasswordResetLinkAsync(user, Input.Email, link);
        }

        // Ответ одинаковый для существующего и несуществующего адреса:
        // не даём перебором выяснять, кто зарегистрирован.
        TempData["Success"] = "Если пользователь с таким e-mail существует, письмо отправлено.";
        return RedirectToPage("/Account/PasswordReset");
    }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Укажите e-mail.")]
        [EmailAddress(ErrorMessage = "Некорректный e-mail.")]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;
    }
}
