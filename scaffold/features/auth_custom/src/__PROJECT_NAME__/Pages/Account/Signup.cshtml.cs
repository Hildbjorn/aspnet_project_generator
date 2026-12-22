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
    IEmailSender<ApplicationUser> emailSender,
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
            UserName = Input.Email,
            Email = Input.Email,
            DisplayName = Input.DisplayName,
            Company = Input.Company,
            Phone = Input.Phone,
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

        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        var link = Url.Page(
            "/Account/ConfirmEmail",
            pageHandler: null,
            values: new { userId = user.Id, token },
            protocol: Request.Scheme)!;

        await emailSender.SendConfirmationLinkAsync(user, Input.Email, link);
        CaptchaService.ClearCookie(Response);

        TempData["Success"] = "Регистрация прошла успешно. Проверьте почту и подтвердите адрес.";
        return RedirectToPage("/Account/ConfirmEmail");
    }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Укажите e-mail.")]
        [EmailAddress(ErrorMessage = "Некорректный e-mail.")]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [StringLength(80, ErrorMessage = "Имя — не длиннее 80 символов.")]
        [Display(Name = "Отображаемое имя")]
        public string? DisplayName { get; set; }

        [StringLength(120, ErrorMessage = "Название компании — не длиннее 120 символов.")]
        [Display(Name = "Компания")]
        public string? Company { get; set; }

        [Phone(ErrorMessage = "Некорректный телефон.")]
        [StringLength(32, ErrorMessage = "Телефон — не длиннее 32 символов.")]
        [Display(Name = "Телефон")]
        public string? Phone { get; set; }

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
