using System.Net;
using System.Text.RegularExpressions;

namespace AscendingDispersionGame.Tests;

/// <summary>Отправка форм как из браузера: токен antiforgery берётся со страницы, где форма отрисована.</summary>
public static partial class FormClientExtensions
{
    public static async Task<HttpResponseMessage> SubmitFormAsync(
        this HttpClient client, string pageUrl, IDictionary<string, string> fields, string? actionUrl = null)
    {
        var form = new Dictionary<string, string>(fields)
        {
            ["__RequestVerificationToken"] = await client.GetAntiforgeryTokenAsync(pageUrl),
        };
        return await client.PostAsync(actionUrl ?? pageUrl, new FormUrlEncodedContent(form));
    }

    /// <summary>Токен со страницы; заодно клиент получает antiforgery-cookie, без которой токен не принимается.</summary>
    public static async Task<string> GetAntiforgeryTokenAsync(this HttpClient client, string pageUrl)
    {
        var page = await client.GetAsync(pageUrl);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var token = AntiforgeryToken().Match(await page.Content.ReadAsStringAsync());
        Assert.True(token.Success, $"На странице {pageUrl} нет токена antiforgery.");
        return token.Groups[1].Value;
    }

    /// <summary>HTML с раскодированными сущностями: Razor кодирует кириллицу в выводимых значениях.</summary>
    public static async Task<string> ReadHtmlAsync(this HttpResponseMessage response) =>
        WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryToken();
}
