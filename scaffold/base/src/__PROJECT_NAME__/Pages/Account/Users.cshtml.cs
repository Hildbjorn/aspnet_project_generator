using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

using __ROOT_NAMESPACE__.Data;

namespace __ROOT_NAMESPACE__.Pages.Account;

[Authorize(Roles = DbSeeder.AdminRole)]
public sealed class UsersModel(UserManager<ApplicationUser> users) : PageModel
{
    public IReadOnlyList<UserRow> Rows { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var all = await users.Users
            .OrderBy(user => user.UserName)
            .ToListAsync();

        var rows = new List<UserRow>(all.Count);
        foreach (var user in all)
        {
            var roles = await users.GetRolesAsync(user);
            rows.Add(new UserRow(
                user.UserName ?? "—",
                string.IsNullOrWhiteSpace(user.Email) ? "—" : user.Email,
                roles.OrderBy(role => role).ToArray(),
                user.CreatedAt.ToLocalTime()));
        }

        Rows = rows;
    }

    public sealed record UserRow(
        string UserName,
        string Email,
        IReadOnlyList<string> Roles,
        DateTime CreatedAt);
}
