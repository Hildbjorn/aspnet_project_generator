using System.Net;
using System.Xml.Linq;

using Apg.Generation;
using Apg.IntegrationTests.Support;

using Microsoft.Data.Sqlite;

namespace Apg.IntegrationTests;

/// <summary>
/// Сквозной сценарий фазы 3: миграции в scaffold, сид администратора через
/// user-secrets, dev-почта и авто-применение миграций при старте в Development.
/// </summary>
[Collection("Generated projects")]
public class DataAndAdminTests
{
    private const string Name = "DataShop";
    private const string AdminEmail = "admin@example.com";
    private const string AdminPassword = "Adm1n!Pass";

    [Fact]
    public async Task Migrations_seed_and_dev_email_work()
    {
        using var temp = new TempDirectory();
        var target = Path.Combine(temp.Path, "admin");

        var tool = await ToolRunner.RunAsync(
            TimeSpan.FromMinutes(5),
            [
                "--preset", "minimal",
                "--name", Name,
                "--target", target,
                "--admin-email", AdminEmail,
                "--admin-username", "admin",
                "--no-runserver",
                "--yes",
            ],
            new Dictionary<string, string?> { ["APG_ADMIN_PASSWORD"] = AdminPassword });

        Assert.True(
            tool.Code == 0,
            $"apg вернул {tool.Code}.{Environment.NewLine}stdout: {tool.StdOut}{Environment.NewLine}stderr: {tool.StdErr}");
        Assert.Contains("администратор создан", tool.StdOut);
        Assert.DoesNotContain(AdminPassword, tool.StdOut);
        Assert.DoesNotContain(AdminPassword, tool.StdErr);

        var projectRelativePath = Path.Combine("src", Name);
        var appDirectory = Path.Combine(target, projectRelativePath);

        // Тест пишет креды в user-secrets реального профиля — убираем за собой.
        using var secrets = new UserSecretsCleanup(Path.Combine(appDirectory, Name + ".csproj"));

        var dbPath = Path.Combine(appDirectory, "App_Data", "app.db");

        Assert.True(File.Exists(dbPath), $"не создана база: {dbPath}");
        Assert.True(
            File.Exists(Path.Combine(appDirectory, "Data", "Migrations", "20260101000000_InitialCreate.cs")),
            "в проект не попала миграция из scaffold");

        await using (var connection = await OpenAsync(dbPath))
        {
            Assert.Equal(1, await ScalarAsync(
                connection,
                $"SELECT COUNT(*) FROM AspNetUsers WHERE Email = '{AdminEmail}' AND EmailConfirmed = 1"));

            Assert.Equal(1, await ScalarAsync(
                connection,
                """
                SELECT COUNT(*)
                FROM AspNetUserRoles ur
                JOIN AspNetRoles r ON r.Id = ur.RoleId
                JOIN AspNetUsers u ON u.Id = ur.UserId
                WHERE u.Email = 'admin@example.com' AND r.Name = 'Administrator'
                """));

            Assert.Equal(1, await ScalarAsync(
                connection,
                $"SELECT COUNT(*) FROM AspNetUsers WHERE Email = '{AdminEmail}' AND PasswordHash IS NOT NULL"));
        }

        // Повторный сид без переменных окружения: креды должны прийти из user-secrets
        // (user-secrets подключаются только в Development — так же, как при `dotnet run`).
        var reseed = await ToolRunner.RunGeneratedAppAsync(
            target,
            projectRelativePath,
            TimeSpan.FromMinutes(2),
            new Dictionary<string, string?> { ["ASPNETCORE_ENVIRONMENT"] = "Development" },
            "--seed-admin");
        Assert.True(reseed.Code == 0, $"повторный сид: {reseed.StdOut}{reseed.StdErr}");

        SqliteConnection.ClearAllPools();
        await using (var connection = await OpenAsync(dbPath))
        {
            Assert.Equal(1, await ScalarAsync(
                connection,
                $"SELECT COUNT(*) FROM AspNetUsers WHERE Email = '{AdminEmail}'"));
        }

        // Dev-почта: команда пишет письмо в App_Data/emails.
        var mail = await ToolRunner.RunGeneratedAppAsync(
            target,
            projectRelativePath,
            TimeSpan.FromMinutes(2),
            environment: null,
            "--send-test-email",
            "check@example.com");
        Assert.True(mail.Code == 0, $"send-test-email: {mail.StdOut}{mail.StdErr}");

        var emailsDirectory = Path.Combine(appDirectory, "App_Data", "emails");
        var emails = Directory.GetFiles(emailsDirectory, "*.eml");
        Assert.True(emails.Length == 1, $"ожидалось одно письмо, найдено {emails.Length}");
        var letter = await File.ReadAllTextAsync(emails[0]);
        Assert.Contains("check@example.com", letter);
        Assert.Contains("Подтверждение почты", letter);

        // Свежий клон: миграции применяются при старте в Development.
        SqliteConnection.ClearAllPools();
        File.Delete(dbPath);
        DeleteIfExists(dbPath + "-wal");
        DeleteIfExists(dbPath + "-shm");

        using var site = GeneratedSite.Start(target, projectRelativePath);
        var (status, _) = await site.WaitForHomeAsync();

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.True(File.Exists(dbPath), "миграции не применились при старте в Development");

        await using (var connection = await OpenAsync(dbPath))
        {
            Assert.Equal(0, await ScalarAsync(connection, "SELECT COUNT(*) FROM AspNetUsers"));
        }
    }

    private static async Task<SqliteConnection> OpenAsync(string path)
    {
        var connection = new SqliteConnection($"Data Source={path}");
        await connection.OpenAsync();
        return connection;
    }

    private static async Task<long> ScalarAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var value = await command.ExecuteScalarAsync();
        return Convert.ToInt64(value);
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    /// <summary>Читает <c>UserSecretsId</c> из csproj и удаляет каталог секретов при Dispose.</summary>
    private sealed class UserSecretsCleanup : IDisposable
    {
        private readonly string? _directory;

        public UserSecretsCleanup(string projectFile)
        {
            if (!File.Exists(projectFile))
            {
                return;
            }

            var id = XDocument.Load(projectFile)
                .Descendants("UserSecretsId")
                .FirstOrDefault()?.Value;

            if (!string.IsNullOrWhiteSpace(id))
            {
                _directory = Path.GetDirectoryName(UserSecretsWriter.GetSecretsPath(id));
            }
        }

        public void Dispose()
        {
            if (_directory is not null && Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
    }
}
