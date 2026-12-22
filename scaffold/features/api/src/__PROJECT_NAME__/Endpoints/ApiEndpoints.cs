using System.Reflection;
using System.Security.Claims;
using __ROOT_NAMESPACE__.Data;
using Microsoft.AspNetCore.Identity;

namespace __ROOT_NAMESPACE__.Endpoints;

public static class ApiEndpoints
{
    public static IEndpointRouteBuilder MapApiEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/health", () => TypedResults.Ok(new
        {
            status = "ok",
            version = typeof(Program).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? "0.0.0",
            utc = DateTime.UtcNow,
        }));

        app.MapGet("/api/me", async (
            ClaimsPrincipal principal,
            UserManager<ApplicationUser> users) =>
        {
            var user = await users.GetUserAsync(principal);
            if (user is null)
            {
                return Results.Unauthorized();
            }

            var roles = await users.GetRolesAsync(user);

            // # feature:auth_identity
            var displayName = user.UserName ?? user.Email ?? string.Empty;
            // # /feature:auth_identity

            // # feature:auth_custom
            var displayName = string.IsNullOrWhiteSpace(user.DisplayName)
                ? user.UserName ?? user.Email ?? string.Empty
                : user.DisplayName;
            // # /feature:auth_custom

            return Results.Ok(new
            {
                id = user.Id,
                email = user.Email,
                userName = user.UserName,
                displayName,
                roles,
            });
        }).RequireAuthorization();

        return app;
    }
}
