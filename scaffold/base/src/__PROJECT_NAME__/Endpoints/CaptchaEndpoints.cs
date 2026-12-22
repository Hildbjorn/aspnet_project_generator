using __ROOT_NAMESPACE__.Services;

namespace __ROOT_NAMESPACE__.Endpoints;

public static class CaptchaEndpoints
{
    public static IEndpointRouteBuilder MapCaptchaEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/captcha-image", (ICaptchaService captcha, HttpContext context) =>
        {
            var image = captcha.Create();

            context.Response.Cookies.Append(
                CaptchaService.CookieName,
                image.Token,
                new CookieOptions
                {
                    HttpOnly = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = context.Request.IsHttps,
                    MaxAge = TimeSpan.FromMinutes(5),
                    Path = "/",
                });
            context.Response.Headers.CacheControl = "no-store, no-cache";

            return Results.File(image.Bytes, "image/png");
        });

        return app;
    }
}
