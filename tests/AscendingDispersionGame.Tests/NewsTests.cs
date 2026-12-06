using System.Net;
using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.News;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static AscendingDispersionGame.Tests.AccountTests;
using static AscendingDispersionGame.Tests.AdminUsersTests;

namespace AscendingDispersionGame.Tests;

[Collection(PostgresCollection.Name)]
public class NewsTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset BaseDate = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Admin_PublishesEditsAndDeletes_GuestSeesFeed()
    {
        await using var app = postgres.CreateApp();
        var admin = await LoginAdminAsync(app);
        var guest = CreateClient(app);
        var adminId = await GetAdminIdAsync(app);

        var created = await admin.SubmitFormAsync("/AdminNews/Create", new Dictionary<string, string>
        {
            ["Title"] = "  Первая новость  ",
            ["Body"] = "Текст новости",
            ["AuthorId"] = "forged-author",
            ["PublishedAt"] = "2000-01-01T00:00:00Z",
        });

        AssertRedirect(created, "/");
        var post = Assert.Single(await ListPostsAsync(app));
        Assert.Equal("Первая новость", post.Title);
        Assert.Equal(adminId, post.AuthorId);
        Assert.True(post.PublishedAt > DateTimeOffset.UtcNow.AddMinutes(-5));
        var feed = await (await guest.GetAsync("/")).ReadHtmlAsync();
        Assert.Contains("Первая новость", feed);
        Assert.Contains("Текст новости", feed);
        Assert.Contains(PostgresFixture.AdminNickname, feed);

        var edited = await admin.SubmitFormAsync($"/AdminNews/Edit/{post.Id}", new Dictionary<string, string>
        {
            ["Title"] = "Исправленная новость",
            ["Body"] = "Новый текст",
        });

        AssertRedirect(edited, "/");
        var stored = Assert.Single(await ListPostsAsync(app));
        Assert.Equal("Исправленная новость", stored.Title);
        Assert.Equal(post.PublishedAt, stored.PublishedAt);
        Assert.Equal(adminId, stored.AuthorId);
        feed = await (await guest.GetAsync("/")).ReadHtmlAsync();
        Assert.Contains("Исправленная новость", feed);
        Assert.DoesNotContain("Первая новость", feed);

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/AdminNews/Delete/{post.Id}")).StatusCode);
        Assert.Single(await ListPostsAsync(app));
        AssertRedirect(await PostAsync(admin, $"/AdminNews/Delete/{post.Id}"), "/");

        Assert.Empty(await ListPostsAsync(app));
        Assert.DoesNotContain("Исправленная новость", await (await guest.GetAsync("/")).ReadHtmlAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(admin, $"/AdminNews/Delete/{post.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/AdminNews/Edit/{post.Id}")).StatusCode);
    }

    [Fact]
    public async Task Feed_IsNewestFirstAndPaged()
    {
        await using var app = postgres.CreateApp();
        var client = CreateClient(app);
        // 12 публикаций: 11-я и 12-я в один момент — порядок между ними задаёт более поздняя вставка.
        for (var i = 1; i <= NewsService.PageSize + 2; i++)
        {
            await AddPostAsync(app, $"Пост-{i:00}", BaseDate.AddMinutes(Math.Min(i, NewsService.PageSize + 1)));
        }

        var first = await (await client.GetAsync("/")).ReadHtmlAsync();
        var second = await (await client.GetAsync("/?page=2")).ReadHtmlAsync();
        var beyond = await (await client.GetAsync("/?page=99")).ReadHtmlAsync();

        string[] wantFirst = ["Пост-12", "Пост-11", "Пост-10", "Пост-09", "Пост-08", "Пост-07", "Пост-06", "Пост-05", "Пост-04", "Пост-03"];
        var positions = wantFirst.Select(title => first.IndexOf(title, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.Order(), positions);
        Assert.DoesNotContain("Пост-02", first);
        Assert.Contains("?page=2", first);

        Assert.True(second.IndexOf("Пост-02", StringComparison.Ordinal) < second.IndexOf("Пост-01", StringComparison.Ordinal));
        Assert.DoesNotContain("Пост-03", second);
        Assert.Contains("Пост-01", beyond);
    }

    [Theory]
    [InlineData("Create")]
    [InlineData("Edit")]
    [InlineData("Delete")]
    public async Task Mutations_ByGuestOrUser_AreRejected(string action)
    {
        await using var app = postgres.CreateApp();
        var player = await RegisterPlayerAsync(app);
        var id = await AddPostAsync(app, "Исходная", BaseDate);
        var fields = new Dictionary<string, string> { ["Title"] = "Взлом", ["Body"] = "Взлом" };
        var url = action == "Create" ? "/AdminNews/Create" : $"/AdminNews/{action}/{id}";

        AssertRedirectToLogin(await CreateClient(app).GetAsync(url));
        AssertAccessDenied(await player.GetAsync(url));
        AssertRedirectToLogin(await CreateClient(app).SubmitFormAsync("/Account/Login", fields, url));
        AssertAccessDenied(await player.SubmitFormAsync("/", fields, url));

        var post = Assert.Single(await ListPostsAsync(app));
        Assert.Equal("Исходная", post.Title);
    }

    [Fact]
    public async Task HtmlLikeText_IsShownAsText()
    {
        await using var app = postgres.CreateApp();
        var admin = await LoginAdminAsync(app);

        AssertRedirect(await admin.SubmitFormAsync("/AdminNews/Create", new Dictionary<string, string>
        {
            ["Title"] = "<b>Жирный</b>",
            ["Body"] = "<script>alert('xss')</script>",
        }), "/");

        var raw = await (await CreateClient(app).GetAsync("/")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("<script>alert", raw);
        Assert.DoesNotContain("<b>", raw);
        Assert.Contains("&lt;script&gt;", raw);
        Assert.Contains("&lt;b&gt;", raw);
    }

    [Theory]
    [InlineData("", "Текст", "Укажите заголовок.")]
    [InlineData("   ", "Текст", "Укажите заголовок.")]
    [InlineData("Заголовок", "", "Укажите текст.")]
    [InlineData("TOO_LONG_TITLE", "Текст", "Заголовок — не длиннее 200 символов.")]
    [InlineData("Заголовок", "TOO_LONG_BODY", "Текст — не длиннее 10000 символов.")]
    public async Task Create_WithInvalidInput_IsRejected(string title, string body, string wantError)
    {
        await using var app = postgres.CreateApp();
        var admin = await LoginAdminAsync(app);
        title = title == "TOO_LONG_TITLE" ? new string('з', NewsPost.TitleMaxLength + 1) : title;
        body = body == "TOO_LONG_BODY" ? new string('т', NewsPost.BodyMaxLength + 1) : body;

        var response = await admin.SubmitFormAsync("/AdminNews/Create", new Dictionary<string, string>
        {
            ["Title"] = title,
            ["Body"] = body,
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(wantError, await response.ReadHtmlAsync());
        Assert.Empty(await ListPostsAsync(app));
    }

    private static async Task<string> GetAdminIdAsync(WebApplicationFactory<Program> app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var admin = await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>()
            .FindByEmailAsync(PostgresFixture.AdminEmail);
        Assert.NotNull(admin);
        return admin.Id;
    }

    private static async Task<int> AddPostAsync(WebApplicationFactory<Program> app, string title, DateTimeOffset publishedAt)
    {
        var authorId = await GetAdminIdAsync(app);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var post = new NewsPost { Title = title, Body = "Текст", PublishedAt = publishedAt, AuthorId = authorId };
        db.NewsPosts.Add(post);
        await db.SaveChangesAsync();
        return post.Id;
    }

    private static async Task<List<NewsPost>> ListPostsAsync(WebApplicationFactory<Program> app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().NewsPosts.AsNoTracking().ToListAsync();
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient admin, string url) =>
        admin.SubmitFormAsync("/", new Dictionary<string, string>(), url);
}
