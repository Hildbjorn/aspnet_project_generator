using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using __ROOT_NAMESPACE__.Data;

namespace __ROOT_NAMESPACE__.Pages.Account;

[Authorize]
public sealed class ProfileModel(UserManager<ApplicationUser> users) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public DateTime CreatedAt { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await users.GetUserAsync(User);
        if (user is null)
        {
            return RedirectToPage("/Account/Login");
        }

        Input = new InputModel
        {
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
        };
        CreatedAt = user.CreatedAt;

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await users.GetUserAsync(User);
        if (user is null)
        {
            return RedirectToPage("/Account/Login");
        }

        CreatedAt = user.CreatedAt;

        if (!ModelState.IsValid)
        {
            return Page();
        }

        user.FirstName = Input.FirstName;
        user.LastName = Input.LastName;

        if (!string.Equals(user.UserName, Input.UserName, StringComparison.Ordinal))
        {
            var renamed = await users.SetUserNameAsync(user, Input.UserName);
            if (!renamed.Succeeded)
            {
                AddErrors(renamed);
                return Page();
            }
        }

        if (!string.Equals(user.Email, Input.Email, StringComparison.OrdinalIgnoreCase))
        {
            var changed = await users.SetEmailAsync(user, Input.Email);
            if (!changed.Succeeded)
            {
                AddErrors(changed);
                return Page();
            }
        }

        var updated = await users.UpdateAsync(user);
        if (!updated.Succeeded)
        {
            AddErrors(updated);
            return Page();
        }

        TempData["Success"] = "Данные успешно обновлены.";
        return RedirectToPage("/Account/Profile");
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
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
    }
}
