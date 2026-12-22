using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using __ROOT_NAMESPACE__.Data;
using __ROOT_NAMESPACE__.Services;

namespace __ROOT_NAMESPACE__.Tests;

/// <summary>
/// Тестовый хост: своя SQLite-БД во временном каталоге, без сида админа
/// и с капчей, у которой фиксированный код.
/// </summary>
public sealed class TestAppFactory : WebApplicationFactory<Program>
{
    private readonly string databasePath =
        Path.Combine(Path.GetTempPath(), $"apg-tests-{Guid.NewGuid():N}.db");

    /// <summary>Каталог, куда dev-отправитель складывает письма.</summary>
    public string EmailDirectory =>
        Path.Combine(Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath, "App_Data", "emails");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Development включает авто-миграции при старте.
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = $"Data Source={databasePath}",
                ["App:SeedAdmin:Email"] = string.Empty,
                ["App:SeedAdmin:UserName"] = string.Empty,
                ["App:SeedAdmin:Password"] = string.Empty,
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ICaptchaService>();
            services.AddSingleton<ICaptchaService, FakeCaptchaService>();
        });
    }

    /// <summary>Создаёт подтверждённого пользователя напрямую через Identity.</summary>
    public async Task<ApplicationUser> CreateUserAsync(
        string userName,
        string email,
        string password,
        bool isAdmin = false)
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
// # feature:auth_identity
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
// # /feature:auth_identity
// # feature:auth_custom
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
// # /feature:auth_custom

        var user = new ApplicationUser
        {
            UserName = userName,
            Email = email,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow,
        };

        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(
                "Не удалось создать пользователя: " +
                string.Join("; ", created.Errors.Select(error => error.Description)));
        }

        if (!isAdmin)
        {
            return user;
        }

        if (!await roles.RoleExistsAsync(DbSeeder.AdminRole))
        {
// # feature:auth_identity
            await roles.CreateAsync(new IdentityRole(DbSeeder.AdminRole));
// # /feature:auth_identity
// # feature:auth_custom
            await roles.CreateAsync(new IdentityRole<Guid>(DbSeeder.AdminRole));
// # /feature:auth_custom
        }

        var added = await users.AddToRoleAsync(user, DbSeeder.AdminRole);
        if (!added.Succeeded)
        {
            throw new InvalidOperationException(
                "Не удалось выдать роль: " +
                string.Join("; ", added.Errors.Select(error => error.Description)));
        }

        return user;
    }

    /// <summary>Файлы писем, которые уже лежали в каталоге.</summary>
    public string[] Emails() =>
        Directory.Exists(EmailDirectory) ? Directory.GetFiles(EmailDirectory, "*.eml") : [];

    /// <summary>Письмо, появившееся после снимка <see cref="Emails"/>.</summary>
    public string NewEmail(string[] before) =>
        Emails()
            .Except(before, StringComparer.OrdinalIgnoreCase)
            .OrderBy(File.GetLastWriteTimeUtc)
            .Last();

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
        {
            return;
        }

        // Пул соединений SQLite держит файл открытым, поэтому сначала закрываем его.
        SqliteConnection.ClearAllPools();

        Delete(databasePath);
        Delete(databasePath + "-wal");
        Delete(databasePath + "-shm");
    }

    private static void Delete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Временный файл в каталоге temp: тест не должен падать из-за очистки.
        }
    }
}
