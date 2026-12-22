using Microsoft.AspNetCore.Identity;

using __ROOT_NAMESPACE__.Data;

namespace __ROOT_NAMESPACE__.Endpoints;

/// <summary>
/// Отдаёт аватар из <c>App_Data/uploads/avatars</c>: владельцу или администратору.
/// Файлы не лежат в <c>wwwroot</c>, поэтому прямой доступ к ним закрыт.
/// </summary>
public static class AvatarEndpoints
{
    public static IEndpointRouteBuilder MapAvatarEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/account/avatar", async (
            HttpContext context,
            UserManager<ApplicationUser> users,
            IWebHostEnvironment environment) =>
        {
            var currentId = users.GetUserId(context.User);
            if (string.IsNullOrEmpty(currentId))
            {
                return Results.Unauthorized();
            }

            var requestedId = context.Request.Query["userId"].ToString();
            var targetId = string.IsNullOrWhiteSpace(requestedId) ? currentId : requestedId;

            if (!string.Equals(targetId, currentId, StringComparison.Ordinal)
                && !context.User.IsInRole(DbSeeder.AdminRole))
            {
                return Results.Forbid();
            }

            var user = await users.FindByIdAsync(targetId);
            if (string.IsNullOrWhiteSpace(user?.AvatarPath))
            {
                return Results.NotFound();
            }

            var directory = Path.Combine(environment.ContentRootPath, "App_Data", "uploads", "avatars");
            var path = Path.Combine(directory, Path.GetFileName(user.AvatarPath));
            if (!File.Exists(path))
            {
                return Results.NotFound();
            }

            var contentType = Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "image/jpeg",
            };

            context.Response.Headers.CacheControl = "private, max-age=300";
            return Results.File(path, contentType);
        }).RequireAuthorization();

        return app;
    }
}
