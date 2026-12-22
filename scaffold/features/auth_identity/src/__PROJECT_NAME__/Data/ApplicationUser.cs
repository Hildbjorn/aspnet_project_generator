using Microsoft.AspNetCore.Identity;

namespace __ROOT_NAMESPACE__.Data;

/// <summary>Пользователь со стандартным строковым ключом и входом по username.</summary>
public class ApplicationUser : IdentityUser
{
    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
