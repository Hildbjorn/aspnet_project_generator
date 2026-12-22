using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using __ROOT_NAMESPACE__.Data;

namespace __ROOT_NAMESPACE__.Pages.Account;

[AllowAnonymous]
public sealed class LoginModel(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> users) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public IActionResult OnGet() =>
        User.Identity?.IsAuthenticated == true ? RedirectToPage("/Index") : Page();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await users.FindByEmailAsync(Input.Email);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Неверный e-mail или пароль.");
            return Page();
        }

        if (await users.IsLockedOutAsync(user))
        {
            ModelState.AddModelError(
                string.Empty,
                "Слишком много неудачных попыток. Повторите через 5 минут.");
            return Page();
        }

        if (!await users.CheckPasswordAsync(user, Input.Password))
        {
            await users.AccessFailedAsync(user);
            ModelState.AddModelError(string.Empty, "Неверный e-mail или пароль.");
            return Page();
        }

        if (!user.EmailConfirmed)
        {
            ModelState.AddModelError(
                string.Empty,
                "Подтвердите e-mail: ссылка есть в письме. В разработке письма лежат в App_Data/emails.");
            return Page();
        }

        await users.ResetAccessFailedCountAsync(user);
        await signInManager.SignInAsync(user, isPersistent: Input.RememberMe);

        TempData["Success"] = "Вход выполнен.";
        return RedirectToLocal(ReturnUrl);
    }

    private IActionResult RedirectToLocal(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToPage("/Index");

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Укажите e-mail.")]
        [EmailAddress(ErrorMessage = "Некорректный e-mail.")]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Укажите пароль.")]
        [Display(Name = "Пароль")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Запомнить меня")]
        public bool RememberMe { get; set; } = true;
    }
}
