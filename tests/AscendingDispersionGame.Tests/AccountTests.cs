using System.Net;
using ascending_dispersion_game.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace AscendingDispersionGame.Tests;

[Collection(PostgresCollection.Name)]
public class AccountTests(PostgresFixture postgres)
{
    internal const string Password = "User-Pass1";
    internal const string LoginError = "Неверный email или пароль";

    [Fact]
    public async Task Account_RegisterLoginEditChangePasswordLogout()
    {
        await using var app = postgres.CreateApp();
        var client = CreateClient(app);

        var registered = await RegisterAsync(client, "player", "player@example.test");
        AssertRedirect(registered, "/Account");
        var cabinet = await (await client.GetAsync("/Account")).ReadHtmlAsync();
        Assert.Contains("player@example.test", cabinet);

        AssertRedirect(await LogoutAsync(client), "/");
        AssertRedirectToLogin(await client.GetAsync("/Account"));
        AssertRedirect(await LoginAsync(client, "player@example.test", Password), "/");

        var edited = await client.SubmitFormAsync("/Account/Edit", new Dictionary<string, string>
        {
            ["Nickname"] = "Игрок",
            ["Email"] = "new@example.test",
        });
        AssertRedirect(edited, "/Account");
        cabinet = await (await client.GetAsync("/Account")).ReadHtmlAsync();
        Assert.Contains("Игрок", cabinet);
        Assert.Contains("new@example.test", cabinet);

        var changed = await ChangePasswordAsync(client, Password, "New-Pass2");
        AssertRedirect(changed, "/Account");
        // Смена пароля не должна выкидывать из текущей сессии.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Account")).StatusCode);

        await LogoutAsync(client);
        Assert.Contains(LoginError, await (await LoginAsync(client, "new@example.test", Password)).ReadHtmlAsync());
        Assert.Contains(LoginError, await (await LoginAsync(client, "player@example.test", "New-Pass2")).ReadHtmlAsync());
        AssertRedirect(await LoginAsync(client, "new@example.test", "New-Pass2"), "/");
    }

    [Theory]
    [InlineData("ADMIN", "other@example.test", "Ник «ADMIN» уже занят")]
    [InlineData("other", "Admin@Example.Test", "Email «Admin@Example.Test» уже занят")]
    public async Task Register_WithTakenNormalizedNicknameOrEmail_IsRejected(string nickname, string email, string wantError)
    {
        await using var app = postgres.CreateApp();
        var client = CreateClient(app);

        var response = await RegisterAsync(client, nickname, email);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(wantError, await response.ReadHtmlAsync());
        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Single(users.Users);
    }

    [Fact]
    public async Task RegisterAndEdit_IgnorePrivilegedFields()
    {
        await using var app = postgres.CreateApp();
        var client = CreateClient(app);
        var privileged = new Dictionary<string, string>
        {
            ["Role"] = Roles.Admin,
            ["Roles"] = Roles.Admin,
            ["IsAdmin"] = "true",
            ["IsBanned"] = "true",
            ["BannedUntil"] = "2099-01-01",
            ["BanReason"] = "x",
            ["DeletedAt"] = "2020-01-01",
            ["Id"] = "forged-id",
        };

        AssertRedirect(await RegisterAsync(client, "player", "player@example.test", privileged), "/Account");
        var edited = await client.SubmitFormAsync("/Account/Edit", new Dictionary<string, string>(privileged)
        {
            ["Nickname"] = "player2",
            ["Email"] = "player@example.test",
        });
        AssertRedirect(edited, "/Account");

        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync("player@example.test");
        Assert.NotNull(user);
        Assert.Equal("player2", user.UserName);
        Assert.NotEqual("forged-id", user.Id);
        Assert.Equal([Roles.User], await users.GetRolesAsync(user));
        Assert.False(user.IsBanned);
        Assert.Null(user.BannedUntil);
        Assert.Null(user.BanReason);
        Assert.Null(user.DeletedAt);
    }

    [Fact]
    public async Task Edit_ToTakenNickname_IsRejectedAndKeepsProfile()
    {
        await using var app = postgres.CreateApp();
        var client = CreateClient(app);
        await RegisterAsync(client, "player", "player@example.test");

        var response = await client.SubmitFormAsync("/Account/Edit", new Dictionary<string, string>
        {
            ["Nickname"] = PostgresFixture.AdminNickname.ToUpperInvariant(),
            ["Email"] = "changed@example.test",
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("уже занят", await response.ReadHtmlAsync());
        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync("player@example.test");
        Assert.NotNull(user);
        Assert.Equal("player", user.UserName);
    }

    [Fact]
    public async Task ChangePassword_WithWrongCurrentPassword_IsRejected()
    {
        await using var app = postgres.CreateApp();
        var client = CreateClient(app);
        await RegisterAsync(client, "player", "player@example.test");

        var response = await ChangePasswordAsync(client, "Wrong-Pass1", "New-Pass2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Неверный пароль", await response.ReadHtmlAsync());
        await LogoutAsync(client);
        AssertRedirect(await LoginAsync(client, "player@example.test", Password), "/");
    }

    [Fact]
    public async Task Login_FailureDoesNotRevealAccountAndLockoutIsNotGameBan()
    {
        await using var app = postgres.CreateApp();
        var client = CreateClient(app);
        await RegisterAsync(client, "player", "player@example.test");
        await LogoutAsync(client);

        var unknown = await (await LoginAsync(client, "nobody@example.test", Password)).ReadHtmlAsync();
        Assert.Contains(LoginError, unknown);
        var maxAttempts = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<IdentityOptions>>()
            .Value.Lockout.MaxFailedAccessAttempts;
        for (var i = 0; i < maxAttempts; i++)
        {
            Assert.Contains(LoginError, await (await LoginAsync(client, "player@example.test", "Wrong-Pass1")).ReadHtmlAsync());
        }

        // После блокировки даже верный пароль даёт то же сообщение.
        Assert.Contains(LoginError, await (await LoginAsync(client, "player@example.test", Password)).ReadHtmlAsync());
        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync("player@example.test");
        Assert.NotNull(user);
        Assert.True(await users.IsLockedOutAsync(user));
        Assert.False(user.IsBanned);
    }

    [Theory]
    [InlineData("/Account/Edit", "/Account/Edit")]
    [InlineData("https://evil.example/", "/")]
    [InlineData("//evil.example/", "/")]
    public async Task Login_RedirectsOnlyToLocalReturnUrl(string returnUrl, string wantLocation)
    {
        await using var app = postgres.CreateApp();
        var client = CreateClient(app);
        await RegisterAsync(client, "player", "player@example.test");
        await LogoutAsync(client);

        var query = $"?returnUrl={Uri.EscapeDataString(returnUrl)}";
        var response = await client.SubmitFormAsync("/Account/Login" + query, new Dictionary<string, string>
        {
            ["Email"] = "player@example.test",
            ["Password"] = Password,
        });

        AssertRedirect(response, wantLocation);
    }

    [Theory]
    [InlineData("/Account")]
    [InlineData("/Account/Edit")]
    [InlineData("/Account/ChangePassword")]
    public async Task ClosedPages_RedirectGuestToLogin(string url)
    {
        await using var app = postgres.CreateApp();
        var client = CreateClient(app);

        AssertRedirectToLogin(await client.GetAsync(url));
    }

    [Fact]
    public async Task Post_WithoutAntiforgeryToken_IsRejected()
    {
        await using var app = postgres.CreateApp();
        var client = CreateClient(app);

        var response = await client.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Nickname"] = "player",
            ["Email"] = "player@example.test",
            ["Password"] = Password,
            ["ConfirmPassword"] = Password,
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    internal static HttpClient CreateClient(WebApplicationFactory<Program> app) =>
        app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    internal static Task<HttpResponseMessage> RegisterAsync(
        HttpClient client, string nickname, string email, IDictionary<string, string>? extra = null) =>
        client.SubmitFormAsync("/Account/Register", new Dictionary<string, string>(extra ?? new Dictionary<string, string>())
        {
            ["Nickname"] = nickname,
            ["Email"] = email,
            ["Password"] = Password,
            ["ConfirmPassword"] = Password,
        });

    internal static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        client.SubmitFormAsync("/Account/Login", new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
        });

    internal static Task<HttpResponseMessage> LogoutAsync(HttpClient client) =>
        client.SubmitFormAsync("/", new Dictionary<string, string>(), "/Account/Logout");

    private static Task<HttpResponseMessage> ChangePasswordAsync(HttpClient client, string current, string next) =>
        client.SubmitFormAsync("/Account/ChangePassword", new Dictionary<string, string>
        {
            ["CurrentPassword"] = current,
            ["NewPassword"] = next,
            ["ConfirmNewPassword"] = next,
        });

    internal static void AssertRedirect(HttpResponseMessage response, string wantLocation)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(wantLocation, response.Headers.Location?.OriginalString);
    }

    internal static void AssertRedirectToLogin(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("http://localhost/Account/Login?ReturnUrl=", response.Headers.Location?.OriginalString);
    }
}
