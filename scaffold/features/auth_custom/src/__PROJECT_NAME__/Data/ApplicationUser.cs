using Microsoft.AspNetCore.Identity;

namespace __ROOT_NAMESPACE__.Data;

/// <summary>Пользователь с ключом <see cref="Guid"/> и входом по e-mail.</summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public string? DisplayName { get; set; }

    public string? Company { get; set; }

    public string? Phone { get; set; }

    /// <summary>Путь относительно <c>App_Data/uploads/avatars</c>; файл не лежит в wwwroot.</summary>
    public string? AvatarPath { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
