using System.Net;
using System.Text.RegularExpressions;

namespace __ROOT_NAMESPACE__.Tests;

/// <summary>
/// Разбор Razor-форм и отправка POST с antiforgery-токеном.
/// </summary>
internal static partial class TestHttp
{
    /// <summary>Открывает страницу <paramref name="path"/>, берёт токен и отправляет туда же форму.</summary>
    public static Task<HttpResponseMessage> SubmitAsync(
        HttpClient client,
        string path,
        params (string Name, string Value)[] fields) => SubmitAsync(client, path, path, fields);

    /// <summary>Токен берётся со страницы <paramref name="tokenPage"/>, форма уходит на <paramref name="path"/>.</summary>
    public static async Task<HttpResponseMessage> SubmitAsync(
        HttpClient client,
        string path,
        string tokenPage,
        params (string Name, string Value)[] fields)
    {
        var html = await GetHtmlAsync(client, tokenPage);
        return await PostAsync(client, path, Token(html), fields);
    }

    public static async Task<string> GetHtmlAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        return await response.Content.ReadAsStringAsync();
    }

    public static Task<HttpResponseMessage> PostAsync(
        HttpClient client,
        string path,
        string antiforgeryToken,
        params (string Name, string Value)[] fields)
    {
        var pairs = fields
            .Select(field => new KeyValuePair<string, string>(field.Name, field.Value))
            .Append(new KeyValuePair<string, string>("__RequestVerificationToken", antiforgeryToken));

        return client.PostAsync(path, new FormUrlEncodedContent(pairs));
    }

    public static Task<HttpResponseMessage> PostHtmlAsync(
        HttpClient client,
        string path,
        string html,
        params (string Name, string Value)[] fields) =>
        PostAsync(client, path, Token(html), fields);

    public static string Token(string html) =>
        WebUtility.HtmlDecode(Antiforgery().Match(html).Groups["value"].Value);

    /// <summary>Значение скрытого поля формы (например, <c>Input.UserId</c>).</summary>
    public static string InputValue(string html, string name) =>
        WebUtility.HtmlDecode(
            Regex.Match(html, $"name=\"{Regex.Escape(name)}\"[^>]*value=\"(?<value>[^\"]*)\"").Groups["value"].Value);

    /// <summary>Ссылка из письма (в dev-письмах HTML-текст).</summary>
    public static string LinkFromEmail(string html, string pathFragment)
    {
        var match = Regex.Match(html, $"href=\"(?<link>[^\"]*{Regex.Escape(pathFragment)}[^\"]*)\"");
        return WebUtility.HtmlDecode(match.Groups["link"].Value);
    }

    [GeneratedRegex("__RequestVerificationToken\"[^>]*value=\"(?<value>[^\"]+)\"")]
    private static partial Regex Antiforgery();
}
