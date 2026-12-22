using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using __ROOT_NAMESPACE__.Data;
using __ROOT_NAMESPACE__.Services;

namespace __ROOT_NAMESPACE__.Pages.Account;

[AllowAnonymous]
public sealed class PasswordResetConfirmModel(UserManager<ApplicationUser> users) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool TokenIsValid { get; private set; }

    public IActionResult OnGet(string? userId, string? token)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
        {
            TokenIsValid = false;
            return Page();
        }

        Input.UserId = userId;
        Input.Token = token;
        TokenIsValid = true;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        TokenIsValid = !string.IsNullOrWhiteSpace(Input.UserId)
            && !string.IsNullOrWhiteSpace(Input.Token);

        foreach (var error in PasswordRules.Validate(Input.Password))
        {
            ModelState.AddModelError("Input.Password", error);
        }

        if (!string.Equals(Input.Password, Input.ConfirmPassword, StringComparison.Ordinal))
        {
            ModelState.AddModelError("Input.ConfirmPassword", "Пароли не совпадают.");
        }

        if (!TokenIsValid || !ModelState.IsValid)
        {
            return Page();
        }

        var user = await users.FindByIdAsync(Input.UserId);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Пользователь не найден.");
            return Page();
        }

        var result = await users.ResetPasswordAsync(user, Input.Token, Input.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        TempData["Success"] = "Пароль изменён. Войдите с новым паролем.";
        return RedirectToPage("/Account/Login");
    }

    public sealed class InputModel
    {
        public string UserId { get; set; } = string.Empty;

        public string Token { get; set; } = string.Empty;

        [Required(ErrorMessage = "Укажите пароль.")]
        [Display(Name = "Новый пароль")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Повторите пароль.")]
        [Display(Name = "Повторите пароль")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
