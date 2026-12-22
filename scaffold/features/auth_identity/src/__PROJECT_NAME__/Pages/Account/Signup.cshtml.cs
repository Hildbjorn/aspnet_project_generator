using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using __ROOT_NAMESPACE__.Data;
using __ROOT_NAMESPACE__.Services;

namespace __ROOT_NAMESPACE__.Pages.Account;

[AllowAnonymous]
public sealed class SignupModel(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signInManager,
    ICaptchaService captcha) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IActionResult OnGet() =>
        User.Identity?.IsAuthenticated == true ? RedirectToPage("/Index") : Page();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!CaptchaService.ValidateRequest(Request, captcha, Input.Captcha))
        {
            ModelState.AddModelError("Input.Captcha", "Неверный код с картинки. Попробуйте ещё раз.");
        }

        foreach (var error in PasswordRules.Validate(Input.Password))
        {
            ModelState.AddModelError("Input.Password", error);
        }

        if (!string.Equals(Input.Password, Input.ConfirmPassword, StringComparison.Ordinal))
        {
            ModelState.AddModelError("Input.ConfirmPassword", "Пароли не совпадают.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = new ApplicationUser
        {
            UserName = Input.UserName,
            Email = Input.Email,
            FirstName = Input.FirstName,
            LastName = Input.LastName,
            CreatedAt = DateTime.UtcNow,
        };

        var result = await users.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        // В этом режиме подтверждение почты не требуется: сразу входим.
        await signInManager.SignInAsync(user, isPersistent: false);
        CaptchaService.ClearCookie(Response);

        TempData["Success"] = "Регистрация прошла успешно. Добро пожаловать!";
        return RedirectToPage("/Account/Profile");
    }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Укажите логин.")]
        [StringLength(64, MinimumLength = 3, ErrorMessage = "Логин — от 3 до 64 символов.")]
        [Display(Name = "Логин")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Укажите e-mail.")]
        [EmailAddress(ErrorMessage = "Некорректный e-mail.")]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [StringLength(64, ErrorMessage = "Имя — не длиннее 64 символов.")]
        [Display(Name = "Имя")]
        public string? FirstName { get; set; }

        [StringLength(64, ErrorMessage = "Фамилия — не длиннее 64 символов.")]
        [Display(Name = "Фамилия")]
        public string? LastName { get; set; }

        [Required(ErrorMessage = "Укажите пароль.")]
        [Display(Name = "Пароль")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Повторите пароль.")]
        [Display(Name = "Повторите пароль")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Введите код с картинки.")]
        [Display(Name = "Код с картинки")]
        public string Captcha { get; set; } = string.Empty;
    }
}
