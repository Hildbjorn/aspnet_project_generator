using __ROOT_NAMESPACE__;
using __ROOT_NAMESPACE__.Data;
using __ROOT_NAMESPACE__.Endpoints;
using __ROOT_NAMESPACE__.Services;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Edi.Captcha;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.WebEncoders;

var builder = WebApplication.CreateBuilder(args);

var dataDir = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(dataDir);

builder.Services.AddRazorPages();
builder.Services.Configure<WebEncoderOptions>(options =>
{
    // Русский текст в Razor остаётся читаемым, а не превращается в &#x...;
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All);
});
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(ResolveConnectionString(
        builder.Configuration.GetConnectionString("Default") ?? "Data Source=App_Data/app.db",
        builder.Environment.ContentRootPath)));

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataDir, "keys")))
    .SetApplicationName("__PROJECT_NAME__");

// # feature:auth_identity
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        ConfigureIdentityOptions(options);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddErrorDescriber<RussianIdentityErrorDescriber>()
    .AddDefaultTokenProviders();
// # /feature:auth_identity

// # feature:auth_custom
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
    {
        ConfigureIdentityOptions(options);
        options.SignIn.RequireConfirmedAccount = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddErrorDescriber<RussianIdentityErrorDescriber>()
    .AddDefaultTokenProviders();
// # /feature:auth_custom

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/account/login";
    options.AccessDeniedPath = "/account/access-denied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddStatelessCaptcha(options =>
{
    options.Letters = builder.Configuration["Captcha:Letters"] ?? "2346789ABCDEFGHJKLMNPRTUVWXYZ";
    options.CodeLength = builder.Configuration.GetValue("Captcha:CodeLength", 4);
    options.TokenExpiration = TimeSpan.FromMinutes(
        builder.Configuration.GetValue("Captcha:TokenExpirationMinutes", 5));
});
builder.Services.AddScoped<ICaptchaService, CaptchaService>();
builder.Services.AddSingleton<IEmailSender<ApplicationUser>, DevEmailSender>();
builder.Services.Configure<AppOptions>(builder.Configuration.GetSection("App"));

var app = builder.Build();

app.UseStatusCodePagesWithReExecute("/Error", "?code={0}");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapCaptchaEndpoints();

// # feature:auth_custom
app.MapAvatarEndpoints();
// # /feature:auth_custom

// # feature:api
app.MapApiEndpoints();
// # /feature:api

if (args.Contains("--seed-admin"))
{
    await app.MigrateAndSeedAsync();
    return;
}

if (args.Contains("--send-test-email"))
{
    await app.SendTestEmailAsync(ReadTestEmailAddress(args));
    return;
}

if (app.Environment.IsDevelopment())
{
    // Свежий клон должен работать без ручного `dotnet ef database update`.
    await app.ApplyMigrationsAsync();
}

app.Run();

static string ReadTestEmailAddress(string[] args)
{
    var index = Array.IndexOf(args, "--send-test-email");
    return index >= 0 && index + 1 < args.Length && !args[index + 1].StartsWith("--", StringComparison.Ordinal)
        ? args[index + 1]
        : "test@example.com";
}

/// <summary>Относительный путь SQLite превращаем в абсолютный от ContentRootPath.</summary>
static string ResolveConnectionString(string connectionString, string contentRootPath)
{
    var builder = new SqliteConnectionStringBuilder(connectionString);
    if (!string.IsNullOrWhiteSpace(builder.DataSource) && !Path.IsPathRooted(builder.DataSource))
    {
        builder.DataSource = Path.Combine(contentRootPath, builder.DataSource);
    }

    return builder.ToString();
}

static void ConfigureIdentityOptions(IdentityOptions options)
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredUniqueChars = 1;

    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    options.User.RequireUniqueEmail = true;
}

public partial class Program;
