using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using __ROOT_NAMESPACE__.Data;

namespace __ROOT_NAMESPACE__.Pages.Account;

[Authorize]
public sealed class ProfileModel(
    UserManager<ApplicationUser> users,
    IWebHostEnvironment environment) : PageModel
{
    private const long MaxAvatarBytes = 2 * 1024 * 1024;
    private static readonly string[] AllowedAvatarExtensions = [".png", ".jpg", ".jpeg", ".webp"];

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string Email { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; }

    public bool HasAvatar { get; private set; }

    public string AvatarUrl => HasAvatar ? $"/account/avatar?v={AvatarVersion}" : "/img/logo.png";

    private long AvatarVersion { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await users.GetUserAsync(User);
        if (user is null)
        {
            return RedirectToPage("/Account/Login");
        }

        FillFrom(user);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await users.GetUserAsync(User);
        if (user is null)
        {
            return RedirectToPage("/Account/Login");
        }

        FillFrom(user);

        if (!ModelState.IsValid)
        {
            return Page();
        }

        user.DisplayName = Input.DisplayName;
        user.Company = Input.Company;
        user.Phone = Input.Phone;

        if (Input.Avatar is { Length: > 0 })
        {
            if (!await TrySaveAvatarAsync(user, Input.Avatar))
            {
                return Page();
            }
        }

        var updated = await users.UpdateAsync(user);
        if (!updated.Succeeded)
        {
            foreach (var error in updated.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        TempData["Success"] = "Данные успешно обновлены.";
        return RedirectToPage("/Account/Profile");
    }

    private void FillFrom(ApplicationUser user)
    {
        Email = user.Email ?? string.Empty;
        CreatedAt = user.CreatedAt;
        HasAvatar = !string.IsNullOrWhiteSpace(user.AvatarPath);
        AvatarVersion = HasAvatar ? ReadAvatarVersion(user.AvatarPath!) : 0;

        Input.DisplayName = user.DisplayName;
        Input.Company = user.Company;
        Input.Phone = user.Phone;
    }

    private long ReadAvatarVersion(string avatarPath)
    {
        var file = new FileInfo(Path.Combine(AvatarsDirectory(), Path.GetFileName(avatarPath)));
        return file.Exists ? file.LastWriteTimeUtc.Ticks : 0;
    }

    private async Task<bool> TrySaveAvatarAsync(ApplicationUser user, IFormFile avatar)
    {
        var extension = Path.GetExtension(avatar.FileName).ToLowerInvariant();

        if (!AllowedAvatarExtensions.Contains(extension))
        {
            ModelState.AddModelError("Input.Avatar", "Поддерживаются только PNG, JPEG и WebP.");
            return false;
        }

        if (avatar.Length > MaxAvatarBytes)
        {
            ModelState.AddModelError("Input.Avatar", "Файл больше 2 МБ.");
            return false;
        }

        var directory = AvatarsDirectory();
        Directory.CreateDirectory(directory);

        var fileName = $"{user.Id}{extension}";
        var path = Path.Combine(directory, fileName);

        await using (var stream = System.IO.File.Create(path))
        {
            await avatar.CopyToAsync(stream);
        }

        if (!string.IsNullOrWhiteSpace(user.AvatarPath))
        {
            var previous = Path.Combine(directory, Path.GetFileName(user.AvatarPath));
            if (!string.Equals(previous, path, StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(previous))
            {
                System.IO.File.Delete(previous);
            }
        }

        user.AvatarPath = fileName;
        HasAvatar = true;
        AvatarVersion = ReadAvatarVersion(fileName);
        return true;
    }

    private string AvatarsDirectory() =>
        Path.Combine(environment.ContentRootPath, "App_Data", "uploads", "avatars");

    public sealed class InputModel
    {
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

        [Display(Name = "Фото")]
        public IFormFile? Avatar { get; set; }
    }
}
