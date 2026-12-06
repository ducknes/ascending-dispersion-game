using System.Net;
using ascending_dispersion_game.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using static AscendingDispersionGame.Tests.AccountTests;

namespace AscendingDispersionGame.Tests;

[Collection(PostgresCollection.Name)]
public class AdminUsersTests(PostgresFixture postgres)
{
    internal const string PlayerEmail = "player@example.test";
    internal const string BanReason = "Причина-маркер";

    [Theory]
    [InlineData("/AdminUsers")]
    [InlineData("/AdminUsers/Create")]
    public async Task Pages_AreOnlyForAdmin(string url)
    {
        await using var app = postgres.CreateApp();
        var guest = CreateClient(app);
        var player = await RegisterPlayerAsync(app);
        var admin = await LoginAdminAsync(app);

        AssertRedirectToLogin(await guest.GetAsync(url));
        AssertAccessDenied(await player.GetAsync(url));
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData("Edit", "Nickname=hacked&Email=hacked@example.test")]
    [InlineData("ResetPassword", "NewPassword=Hacked-Pass1&ConfirmNewPassword=Hacked-Pass1")]
    [InlineData("Ban", "Reason=x")]
    [InlineData("Unban", "")]
    [InlineData("Delete", "")]
    [InlineData("Restore", "")]
    public async Task DirectPosts_ByGuestOrUser_AreRejected(string action, string query)
    {
        await using var app = postgres.CreateApp();
        var player = await RegisterPlayerAsync(app);
        var victimId = await CreateUserAsync(app, "victim", "victim@example.test");
        var fields = ParseFields(query);

        var byGuest = await CreateClient(app).SubmitFormAsync("/Account/Login", fields, $"/AdminUsers/{action}/{victimId}");
        var byUser = await player.SubmitFormAsync("/", fields, $"/AdminUsers/{action}/{victimId}");

        AssertRedirectToLogin(byGuest);
        AssertAccessDenied(byUser);
        var victim = await FindAsync(app, "victim@example.test");
        Assert.Equal("victim", victim.UserName);
        Assert.False(victim.IsBanned);
        Assert.Null(victim.DeletedAt);
    }

    [Theory]
    [InlineData("Edit", "Nickname=hacked&Email=hacked@example.test")]
    [InlineData("ResetPassword", "NewPassword=Hacked-Pass1&ConfirmNewPassword=Hacked-Pass1")]
    [InlineData("Ban", "Reason=x")]
    [InlineData("Unban", "")]
    [InlineData("Delete", "")]
    [InlineData("Restore", "")]
    public async Task Actions_OnAdminAccount_AreNotFound(string action, string query)
    {
        await using var app = postgres.CreateApp();
        var admin = await LoginAdminAsync(app);
        var adminId = (await FindAsync(app, PostgresFixture.AdminEmail)).Id;

        var response = await admin.SubmitFormAsync("/AdminUsers", ParseFields(query), $"/AdminUsers/{action}/{adminId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        if (action is not ("Unban" or "Restore"))
        {
            Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/AdminUsers/{action}/{adminId}")).StatusCode);
        }

        var stored = await FindAsync(app, PostgresFixture.AdminEmail);
        Assert.Equal(PostgresFixture.AdminNickname, stored.UserName);
        Assert.False(stored.IsBanned);
        Assert.Null(stored.DeletedAt);
        AssertRedirect(await LoginAsync(CreateClient(app), PostgresFixture.AdminEmail, PostgresFixture.AdminPassword), "/");
    }

    [Fact]
    public async Task Admin_ManagesUserThroughFullCycle()
    {
        await using var app = postgres.CreateApp();
        var admin = await LoginAdminAsync(app);

        var created = await admin.SubmitFormAsync("/AdminUsers/Create", new Dictionary<string, string>
        {
            ["Nickname"] = "player",
            ["Email"] = PlayerEmail,
            ["Password"] = Password,
            ["ConfirmPassword"] = Password,
            ["Role"] = Roles.Admin,
        });
        AssertRedirect(created, "/AdminUsers");
        var user = await FindAsync(app, PlayerEmail);
        Assert.Equal([Roles.User], await GetRolesAsync(app, user));
        Assert.Contains("player", await (await admin.GetAsync("/AdminUsers")).ReadHtmlAsync());

        var player = CreateClient(app);
        AssertRedirect(await LoginAsync(player, PlayerEmail, Password), "/");

        var edited = await admin.SubmitFormAsync($"/AdminUsers/Edit/{user.Id}", new Dictionary<string, string>
        {
            ["Nickname"] = "Игрок",
            ["Email"] = "new@example.test",
        });
        AssertRedirect(edited, "/AdminUsers");
        Assert.Equal("Игрок", (await FindAsync(app, "new@example.test")).UserName);

        var reset = await admin.SubmitFormAsync($"/AdminUsers/ResetPassword/{user.Id}", new Dictionary<string, string>
        {
            ["NewPassword"] = "Reset-Pass2",
            ["ConfirmNewPassword"] = "Reset-Pass2",
        });
        AssertRedirect(reset, "/AdminUsers");
        // Сброс пароля отзывает уже выданную cookie.
        AssertRedirectToLogin(await player.GetAsync("/Account"));
        Assert.Contains(LoginError, await (await LoginAsync(player, "new@example.test", Password)).ReadHtmlAsync());
        AssertRedirect(await LoginAsync(player, "new@example.test", "Reset-Pass2"), "/");

        AssertRedirect(await BanAsync(admin, user.Id, until: null), "/AdminUsers");
        var cabinet = await (await player.GetAsync("/Account")).ReadHtmlAsync();
        Assert.Contains("Бессрочно", cabinet);
        Assert.Contains(BanReason, cabinet);

        AssertRedirect(await PostActionAsync(admin, "Unban", user.Id), "/AdminUsers");
        Assert.DoesNotContain(BanReason, await (await player.GetAsync("/Account")).ReadHtmlAsync());
        var unbanned = await FindAsync(app, "new@example.test");
        Assert.False(unbanned.IsBanned);
        Assert.Null(unbanned.BanReason);
    }

    [Fact]
    public async Task Delete_RevokesCookieKeepsDataAndRestoreReturnsSameAccount()
    {
        await using var app = postgres.CreateApp();
        var admin = await LoginAdminAsync(app);
        var player = await RegisterPlayerAsync(app);
        var user = await FindAsync(app, PlayerEmail);
        AssertRedirect(await BanAsync(admin, user.Id, until: null), "/AdminUsers");
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/AdminUsers/Delete/{user.Id}")).StatusCode);
        Assert.Null((await FindAsync(app, PlayerEmail)).DeletedAt);

        AssertRedirect(await PostActionAsync(admin, "Delete", user.Id), "/AdminUsers");

        AssertRedirectToLogin(await player.GetAsync("/Account"));
        Assert.Contains(LoginError, await (await LoginAsync(player, PlayerEmail, Password)).ReadHtmlAsync());
        Assert.Contains("Скрыт", await (await admin.GetAsync("/AdminUsers")).ReadHtmlAsync());
        var takenEmail = await RegisterAsync(CreateClient(app), "other", PlayerEmail);
        Assert.Contains("уже занят", await takenEmail.ReadHtmlAsync());
        var takenNickname = await RegisterAsync(CreateClient(app), "PLAYER", "other@example.test");
        Assert.Contains("уже занят", await takenNickname.ReadHtmlAsync());

        AssertRedirect(await PostActionAsync(admin, "Restore", user.Id), "/AdminUsers");

        AssertRedirect(await LoginAsync(player, PlayerEmail, Password), "/");
        var restored = await FindAsync(app, PlayerEmail);
        Assert.Equal(user.Id, restored.Id);
        Assert.Null(restored.DeletedAt);
        // Восстановление не снимает бан.
        Assert.Contains(BanReason, await (await player.GetAsync("/Account")).ReadHtmlAsync());
    }

    [Fact]
    public async Task TimedBan_ExpiresByItself()
    {
        var clock = new ManualTimeProvider(DateTimeOffset.UtcNow);
        await using var root = postgres.CreateApp();
        var app = root.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(clock)));
        var admin = await LoginAdminAsync(app);
        var player = await RegisterPlayerAsync(app);
        var id = (await FindAsync(app, PlayerEmail)).Id;

        AssertRedirect(await BanAsync(admin, id, until: clock.GetUtcNow().AddHours(1)), "/AdminUsers");
        Assert.Contains(BanReason, await (await player.GetAsync("/Account")).ReadHtmlAsync());

        clock.Now = clock.Now.AddHours(2);

        Assert.DoesNotContain(BanReason, await (await player.GetAsync("/Account")).ReadHtmlAsync());
        Assert.DoesNotContain(BanReason, await (await admin.GetAsync("/AdminUsers")).ReadHtmlAsync());
    }

    [Fact]
    public async Task Ban_WithPastDate_IsRejected()
    {
        await using var app = postgres.CreateApp();
        var admin = await LoginAdminAsync(app);
        await RegisterPlayerAsync(app);
        var id = (await FindAsync(app, PlayerEmail)).Id;

        var response = await BanAsync(admin, id, until: DateTimeOffset.UtcNow.AddHours(-1));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("должна быть в будущем", await response.ReadHtmlAsync());
        Assert.False((await FindAsync(app, PlayerEmail)).IsBanned);
    }

    internal static async Task<HttpClient> RegisterPlayerAsync(WebApplicationFactory<Program> app)
    {
        var client = CreateClient(app);
        AssertRedirect(await RegisterAsync(client, "player", PlayerEmail), "/Account");
        return client;
    }

    internal static async Task<HttpClient> LoginAdminAsync(WebApplicationFactory<Program> app)
    {
        var client = CreateClient(app);
        AssertRedirect(await LoginAsync(client, PostgresFixture.AdminEmail, PostgresFixture.AdminPassword), "/");
        return client;
    }

    internal static async Task<string> CreateUserAsync(WebApplicationFactory<Program> app, string nickname, string email)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = nickname, Email = email };
        Assert.True((await users.CreateAsync(user, Password)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, Roles.User)).Succeeded);
        return user.Id;
    }

    internal static async Task<ApplicationUser> FindAsync(WebApplicationFactory<Program> app, string email)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var user = await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByEmailAsync(email);
        Assert.NotNull(user);
        return user;
    }

    private static async Task<IList<string>> GetRolesAsync(WebApplicationFactory<Program> app, ApplicationUser user)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().GetRolesAsync(user);
    }

    /// <summary>Поле datetime-local заполняется в локальном времени сервера, как в браузере администратора.</summary>
    internal static Task<HttpResponseMessage> BanAsync(HttpClient admin, string id, DateTimeOffset? until)
    {
        var fields = new Dictionary<string, string> { ["Reason"] = BanReason };
        if (until is { } value)
        {
            fields["Until"] = value.ToLocalTime().ToString("yyyy-MM-ddTHH:mm:ss");
        }

        return admin.SubmitFormAsync($"/AdminUsers/Ban/{id}", fields);
    }

    internal static Task<HttpResponseMessage> PostActionAsync(HttpClient admin, string action, string id) =>
        admin.SubmitFormAsync("/AdminUsers", new Dictionary<string, string>(), $"/AdminUsers/{action}/{id}");

    private static Dictionary<string, string> ParseFields(string query) =>
        query.Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => pair[0], pair => pair[1]);

    internal static void AssertAccessDenied(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("http://localhost/Account/AccessDenied", response.Headers.Location?.OriginalString);
    }
}
