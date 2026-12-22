using System.Net;
using System.Net.Http.Headers;

using Microsoft.AspNetCore.Mvc.Testing;

using __ROOT_NAMESPACE__.Data;
using __ROOT_NAMESPACE__.Services;

namespace __ROOT_NAMESPACE__.Tests;

/// <summary>Страницы аккаунта: регистрация с капчей, вход/выход, профиль, роли, письма.</summary>
public sealed class AccountTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    private const string Password = "Test1234!";

    [Theory]
    [InlineData("/account/login")]
    [InlineData("/account/signup")]
    [InlineData("/account/password-reset")]
    [InlineData("/account/password-reset/confirm")]
    [InlineData("/account/confirm-email")]
    [InlineData("/account/access-denied")]
    public async Task Account_pages_open_anonymously(string path)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Profile_requires_login()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync("/account/profile");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/account/login", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Signup_without_captcha_shows_error()
    {
        using var client = CreateClient();

        using var response = await TestHttp.SubmitAsync(
            client,
            "/account/signup",
            ("Input.Email", UniqueEmail()),
// # feature:auth_identity
            ("Input.UserName", UniqueUserName()),
// # /feature:auth_identity
            ("Input.Password", Password),
            ("Input.ConfirmPassword", Password),
            ("Input.Captcha", "0000"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Неверный код с картинки", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Signup_with_captcha_creates_account()
    {
        using var client = CreateClient();
        var email = UniqueEmail();

        // Первый запрос ставит cookie с токеном капчи.
        using var captcha = await client.GetAsync("/captcha-image");
        Assert.Equal(HttpStatusCode.OK, captcha.StatusCode);

        using var response = await TestHttp.SubmitAsync(
            client,
            "/account/signup",
            ("Input.Email", email),
// # feature:auth_identity
            ("Input.UserName", UniqueUserName()),
            ("Input.FirstName", "Иван"),
            ("Input.LastName", "Тестов"),
// # /feature:auth_identity
// # feature:auth_custom
            ("Input.DisplayName", "Иван Тестов"),
            ("Input.Company", "ACME"),
            ("Input.Phone", "+7 900 000-00-00"),
// # /feature:auth_custom
            ("Input.Password", Password),
            ("Input.ConfirmPassword", Password),
            ("Input.Captcha", FakeCaptchaService.Code));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
// # feature:auth_identity
        // В этом режиме вход выполняется сразу после регистрации.
        Assert.Equal("/account/profile", response.Headers.Location!.OriginalString);

        using var profile = await client.GetAsync("/account/profile");
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        Assert.Contains(email, await profile.Content.ReadAsStringAsync());
// # /feature:auth_identity
// # feature:auth_custom
        // В этом режиме сначала нужно подтвердить почту.
        Assert.Equal("/account/confirm-email", response.Headers.Location!.OriginalString);

        using var profile = await client.GetAsync("/account/profile");
        Assert.Equal(HttpStatusCode.Redirect, profile.StatusCode);
// # /feature:auth_custom
    }

    [Fact]
    public async Task Login_and_logout_work()
    {
        var user = await factory.CreateUserAsync(UniqueUserName(), UniqueEmail(), Password);
        using var client = CreateClient();

        using var login = await LoginAsync(client, user);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        using var profile = await client.GetAsync("/account/profile");
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        Assert.Contains(user.Email!, await profile.Content.ReadAsStringAsync());

        // Токен для выхода берём с профиля: сама страница выхода формы не содержит.
        using var logout = await TestHttp.SubmitAsync(client, "/account/logout", "/account/profile");
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);

        using var after = await client.GetAsync("/account/profile");
        Assert.Equal(HttpStatusCode.Redirect, after.StatusCode);
    }

    [Fact]
    public async Task Users_page_is_available_only_to_admin()
    {
        var user = await factory.CreateUserAsync(UniqueUserName(), UniqueEmail(), Password);
        using var client = CreateClient();
        using var login = await LoginAsync(client, user);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        using var denied = await client.GetAsync("/account/users");
        Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
        Assert.Contains("/account/access-denied", denied.Headers.Location!.OriginalString);

        var admin = await factory.CreateUserAsync(UniqueUserName(), UniqueEmail(), Password, isAdmin: true);
        using var adminClient = CreateClient();
        using var adminLogin = await LoginAsync(adminClient, admin);
        Assert.Equal(HttpStatusCode.Redirect, adminLogin.StatusCode);

        using var page = await adminClient.GetAsync("/account/users");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains(admin.Email!, await page.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Password_reset_link_changes_password()
    {
        var email = UniqueEmail();
        var user = await factory.CreateUserAsync(UniqueUserName(), email, Password);
        using var client = CreateClient();

        var before = factory.Emails();
        using var requested = await TestHttp.SubmitAsync(
            client,
            "/account/password-reset",
            ("Input.Email", email));
        Assert.Equal(HttpStatusCode.Redirect, requested.StatusCode);

        var mail = File.ReadAllText(factory.NewEmail(before));
        var link = TestHttp.LinkFromEmail(mail, "/account/password-reset/confirm");
        var html = await TestHttp.GetHtmlAsync(client, new Uri(link).PathAndQuery);
        Assert.Contains("Новый пароль", html);

        const string newPassword = "NewPass123!";
        using var changed = await TestHttp.PostHtmlAsync(
            client,
            "/account/password-reset/confirm",
            html,
            ("Input.UserId", TestHttp.InputValue(html, "Input.UserId")),
            ("Input.Token", TestHttp.InputValue(html, "Input.Token")),
            ("Input.Password", newPassword),
            ("Input.ConfirmPassword", newPassword));
        Assert.Equal(HttpStatusCode.Redirect, changed.StatusCode);

        using var login = await LoginAsync(client, user, newPassword);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
    }

// # feature:auth_custom
    [Fact]
    public async Task Signup_sends_confirmation_email_and_activates_account()
    {
        using var client = CreateClient();
        var email = UniqueEmail();
        var before = factory.Emails();

        using var captcha = await client.GetAsync("/captcha-image");
        Assert.Equal(HttpStatusCode.OK, captcha.StatusCode);

        using var response = await TestHttp.SubmitAsync(
            client,
            "/account/signup",
            ("Input.Email", email),
            ("Input.DisplayName", "Новый Пользователь"),
            ("Input.Password", Password),
            ("Input.ConfirmPassword", Password),
            ("Input.Captcha", FakeCaptchaService.Code));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var mail = File.ReadAllText(factory.NewEmail(before));
        Assert.Contains("Подтверждение почты", mail);

        var link = TestHttp.LinkFromEmail(mail, "/account/confirm-email");
        var html = await TestHttp.GetHtmlAsync(client, new Uri(link).PathAndQuery);
        Assert.Contains("Почта подтверждена", html);

        using var login = await TestHttp.SubmitAsync(
            client,
            "/account/login",
            ("Input.Email", email),
            ("Input.Password", Password));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        using var profile = await client.GetAsync("/account/profile");
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
    }

    [Fact]
    public async Task Avatar_is_served_only_to_owner_or_admin()
    {
        var owner = await factory.CreateUserAsync(UniqueUserName(), UniqueEmail(), Password);
        var other = await factory.CreateUserAsync(UniqueUserName(), UniqueEmail(), Password);

        using var ownerClient = CreateClient();
        using var login = await LoginAsync(ownerClient, owner);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var html = await TestHttp.GetHtmlAsync(ownerClient, "/account/profile");
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("Владелец"), "Input.DisplayName");
        form.Add(new StringContent(TestHttp.Token(html)), "__RequestVerificationToken");
        var file = new ByteArrayContent(TestImages.Png);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "Input.Avatar", "avatar.png");

        using var uploaded = await ownerClient.PostAsync("/account/profile", form);
        Assert.Equal(HttpStatusCode.Redirect, uploaded.StatusCode);

        using var picture = await ownerClient.GetAsync("/account/avatar");
        Assert.Equal(HttpStatusCode.OK, picture.StatusCode);
        Assert.Equal("image/png", picture.Content.Headers.ContentType?.MediaType);

        using var otherClient = CreateClient();
        using var otherLogin = await LoginAsync(otherClient, other);
        Assert.Equal(HttpStatusCode.Redirect, otherLogin.StatusCode);

        using var forbidden = await otherClient.GetAsync($"/account/avatar?userId={owner.Id}");
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("/account/access-denied", forbidden.Headers.Location!.OriginalString);
    }
// # /feature:auth_custom

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private static Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        ApplicationUser user,
        string password = Password) =>
        TestHttp.SubmitAsync(
            client,
            "/account/login",
// # feature:auth_identity
            ("Input.UserName", user.UserName!),
// # /feature:auth_identity
// # feature:auth_custom
            ("Input.Email", user.Email!),
// # /feature:auth_custom
            ("Input.Password", password));

    private static string UniqueEmail() => $"user-{Guid.NewGuid():N}@example.com";

    private static string UniqueUserName() => "user" + Guid.NewGuid().ToString("N")[..10];
}
