using System.Net;

using Apg.IntegrationTests.Support;

namespace Apg.IntegrationTests;

/// <summary>
/// Сквозной сценарий фазы 4: страницы аккаунта в сгенерированном проекте
/// и его собственный набор тестов (капча, вход, роли, письма).
/// </summary>
[Collection("Generated projects")]
public class AccountPagesTests
{
    [Theory]
    [InlineData("identity")]
    [InlineData("custom")]
    public async Task Account_pages_work_and_generated_tests_pass(string auth)
    {
        using var temp = new TempDirectory();
        const string name = "AccountShop";
        var target = Path.Combine(temp.Path, auth);

        var tool = await ToolRunner.RunAsync(
            TimeSpan.FromMinutes(5),
            [
                "--preset", "minimal",
                "--auth", auth,
                "--name", name,
                "--target", target,
                "--tests",
                "--no-admin",
                "--no-runserver",
                "--yes",
            ]);

        Assert.True(
            tool.Code == 0,
            $"apg вернул {tool.Code}.{Environment.NewLine}stdout: {tool.StdOut}{Environment.NewLine}stderr: {tool.StdErr}");

        var projectRelativePath = Path.Combine("src", name);
        var accountPages = Path.Combine(target, projectRelativePath, "Pages", "Account");

        foreach (var page in new[] { "Login", "Signup", "Logout", "Profile", "Users", "PasswordReset", "PasswordResetConfirm", "ConfirmEmail", "AccessDenied" })
        {
            Assert.True(
                File.Exists(Path.Combine(accountPages, page + ".cshtml")),
                $"в проект не попала страница {page}.cshtml");
        }

        Assert.True(
            File.Exists(Path.Combine(target, "src", name + ".Tests", name + ".Tests.csproj")),
            "не создан тестовый проект из фичи tests");

        using (var site = GeneratedSite.Start(target, projectRelativePath))
        {
            var (status, body) = await site.WaitForHomeAsync();

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Contains("/account/login", body);

            using var handler = new HttpClientHandler { AllowAutoRedirect = false };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };

            foreach (var path in new[]
                     {
                         "/account/login",
                         "/account/signup",
                         "/account/password-reset",
                         "/account/password-reset/confirm",
                         "/account/confirm-email",
                         "/account/access-denied",
                     })
            {
                using var page = await client.GetAsync(site.BaseUrl + path);
                Assert.Equal(HttpStatusCode.OK, page.StatusCode);
            }

            using var profile = await client.GetAsync(site.BaseUrl + "/account/profile");
            Assert.Equal(HttpStatusCode.Redirect, profile.StatusCode);
            Assert.Contains("/account/login", profile.Headers.Location!.OriginalString);
        }

        var tests = await ToolRunner.RunDotnetAsync(
            target,
            ["test", name + ".sln", "--no-build", "--nologo"],
            TimeSpan.FromMinutes(5));

        Assert.True(
            tests.Code == 0,
            $"тесты сгенерированного проекта упали.{Environment.NewLine}stdout: {tests.StdOut}{Environment.NewLine}stderr: {tests.StdErr}");
    }
}
