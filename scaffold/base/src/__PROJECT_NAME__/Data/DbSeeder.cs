using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using __ROOT_NAMESPACE__.Services;

namespace __ROOT_NAMESPACE__.Data;

/// <summary>Применяет миграции и создаёт администратора (команда <c>--seed-admin</c>).</summary>
public static class DbSeeder
{
    public const string AdminRole = "Administrator";

    /// <summary>Применяет миграции; вызывается и при старте в Development (свежий клон).</summary>
    public static async Task ApplyMigrationsAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    /// <summary>
    /// Проверка dev-почты: пишет письмо в <c>App_Data/emails</c> без SMTP.
    /// Вызывается командой <c>--send-test-email &lt;адрес&gt;</c>.
    /// </summary>
    public static async Task SendTestEmailAsync(this WebApplication app, string address)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var sender = services.GetRequiredService<IEmailSender<ApplicationUser>>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DevEmail");

        var user = new ApplicationUser { UserName = address, Email = address, EmailConfirmed = true };
        await sender.SendConfirmationLinkAsync(user, address, "http://localhost:8000/account/confirm-email?token=dev");

        logger.LogInformation("Тестовое письмо для {Address} записано в App_Data/emails.", address);
    }

    public static async Task MigrateAndSeedAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("SeedAdmin");

        var db = services.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        // # feature:auth_identity
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roleManager.RoleExistsAsync(AdminRole))
        {
            await roleManager.CreateAsync(new IdentityRole(AdminRole));
        }
        // # /feature:auth_identity

        // # feature:auth_custom
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        if (!await roleManager.RoleExistsAsync(AdminRole))
        {
            await roleManager.CreateAsync(new IdentityRole<Guid>(AdminRole));
        }
        // # /feature:auth_custom

        var seed = services.GetRequiredService<IOptions<AppOptions>>().Value.SeedAdmin;
        var email = FirstNonEmpty(
            app.Configuration["App:SeedAdmin:Email"],
            seed.Email);
        var password = FirstNonEmpty(
            app.Configuration["App:SeedAdmin:Password"],
            seed.Password);

        // # feature:auth_identity
        var userName = FirstNonEmpty(
            app.Configuration["App:SeedAdmin:UserName"],
            seed.UserName,
            "admin");
        // # /feature:auth_identity

        // # feature:auth_custom
        var userName = email;
        // # /feature:auth_custom

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Не заданы App:SeedAdmin:Email и App:SeedAdmin:Password. " +
                "Используйте user-secrets или переменные окружения.");
        }

        var passwordErrors = PasswordRules.Validate(password);
        if (passwordErrors.Count > 0)
        {
            throw new InvalidOperationException(
                "Пароль администратора не соответствует политике: " +
                string.Join(" ", passwordErrors));
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = userName,
                Email = email,
                EmailConfirmed = true,
            };

            // # feature:auth_custom
            user.DisplayName = userName;
            // # /feature:auth_custom

            var created = await userManager.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException(
                    "Не удалось создать администратора: " +
                    string.Join("; ", created.Errors.Select(error => error.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(user, AdminRole))
        {
            await userManager.AddToRoleAsync(user, AdminRole);
        }

        logger.LogInformation("Администратор {Email} готов.", email);
    }

    private static string FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;
}
