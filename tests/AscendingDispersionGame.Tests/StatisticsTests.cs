using System.Net;
using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services;
using ascending_dispersion_game.Services.Statistics;
using ascending_dispersion_game.ViewModels.Statistics;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static AscendingDispersionGame.Tests.AccountTests;
using static AscendingDispersionGame.Tests.AdminUsersTests;

namespace AscendingDispersionGame.Tests;

[Collection(PostgresCollection.Name)]
public class StatisticsTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Totals_IncludeFinishedAndExpired_ExcludeActive()
    {
        await using var app = postgres.CreateApp();
        var seed = await SeedAsync(app);

        var all = await GetGeneralAsync(app, new StatisticsQuery());
        var classic = await GetGeneralAsync(app, new StatisticsQuery(Level: DifficultyLevel.Easy));
        var alice = await GetGeneralAsync(app, new StatisticsQuery(Player: " ALICE "));
        var personal = await GetPersonalAsync(app, seed.Alice);
        var carol = await GetPersonalAsync(app, seed.Carol);

        Assert.Equal(
            [("alice", false, 2, 5, 1, 6), ("bob", true, 1, 5, 0, 5), ("carol", false, 2, 5, 3, 3)],
            all.Players.Items.Select(Row));
        Assert.Equal(5, all.History.Items.Count);
        Assert.Equal(
            [("alice", false, 1, 3, 1, 2), ("bob", true, 1, 5, 0, 5), ("carol", false, 1, 1, 1, 0)],
            classic.Players.Items.Select(Row));
        Assert.Equal(["alice", "bob", "carol"], classic.History.Items.Select(g => g.Nickname).Order());
        Assert.Equal([("alice", false, 2, 5, 1, 6)], alice.Players.Items.Select(Row));
        Assert.All(alice.History.Items, g => Assert.Equal("alice", g.Nickname));

        Assert.Equal((2, 5, 1, 6), (personal.Games, personal.Solved, personal.Mistakes, personal.Score));
        Assert.Equal([(DifficultyLevel.Medium, 2, 4), (DifficultyLevel.Easy, 3, 2)], personal.History.Items.Select(g => (g.Level, g.SolvedCount, g.Score)));
        // Незакрытая истёкшая игра считается завершённой по времени в момент дедлайна.
        var expired = carol.History.Items[0];
        Assert.Equal((GameEndReason.TimeExpired, seed.Now.AddMinutes(-10), 4), (expired.EndReason, expired.FinishedAt, expired.SolvedCount));
        Assert.Equal(GameEndReason.Banned, carol.History.Items[1].EndReason);
    }

    [Fact]
    public async Task NoGames_GivesZeroTotals()
    {
        await using var app = postgres.CreateApp();
        var id = await CreateUserAsync(app, "alice", "alice@example.test");

        var personal = await GetPersonalAsync(app, id);

        Assert.Equal((0, 0, 0, 0, 1), (personal.Games, personal.Solved, personal.Mistakes, personal.Score, personal.History.TotalPages));
        Assert.Empty(personal.History.Items);
    }

    [Fact]
    public async Task History_IsPagedNewestFirst()
    {
        await using var app = postgres.CreateApp();
        var id = await CreateUserAsync(app, "alice", "alice@example.test");
        var now = WholeSecondsNow();
        // 22 игры, у двух последних одинаковый момент завершения: порядок между ними произвольный, но устойчивый.
        for (var i = 1; i <= StatisticsService.PageSize + 2; i++)
        {
            await AddGameAsync(app, id, solved: i, finishedAt: now.AddMinutes(-100 + Math.Min(i, StatisticsService.PageSize + 1)));
        }

        var first = await GetPersonalAsync(app, id, page: 1);
        var second = await GetPersonalAsync(app, id, page: 2);
        var beyond = await GetPersonalAsync(app, id, page: 99);

        Assert.Equal(2, first.History.TotalPages);
        Assert.Equal(StatisticsService.PageSize, first.History.Items.Count);
        Assert.Equal([2, 1], second.History.Items.Select(g => g.SolvedCount));
        Assert.Equal(2, beyond.History.Page);
        var solved = first.History.Items.Select(g => g.SolvedCount).ToList();
        Assert.Equal([21, 22], solved.Take(2).Order());
        Assert.Equal(Enumerable.Range(3, 18).Reverse(), solved.Skip(2));
        Assert.Equal(solved, (await GetPersonalAsync(app, id)).History.Items.Select(g => g.SolvedCount));
    }

    [Fact]
    public async Task Access_GuestDenied_BannedAndAdminAllowed()
    {
        await using var app = postgres.CreateApp();
        var guest = CreateClient(app);
        var admin = await LoginAdminAsync(app);
        var player = await RegisterPlayerAsync(app);
        AssertRedirect(await BanAsync(admin, (await FindAsync(app, PlayerEmail)).Id, until: null), "/AdminUsers");

        AssertRedirectToLogin(await guest.GetAsync("/Statistics"));
        AssertRedirectToLogin(await guest.GetAsync("/Statistics/My"));
        Assert.Equal(HttpStatusCode.OK, (await player.GetAsync("/Statistics")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await player.GetAsync("/Statistics/My")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/Statistics")).StatusCode);
        // Администратор не играет, личной статистики у него нет.
        AssertAccessDenied(await admin.GetAsync("/Statistics/My"));
    }

    [Fact]
    public async Task GeneralPage_MarksDeletedAccounts_HidesPrivateFields()
    {
        await using var app = postgres.CreateApp();
        var seed = await SeedAsync(app);
        var admin = await LoginAdminAsync(app);

        var html = await (await admin.GetAsync("/Statistics?Level=Easy&playersPage=1")).ReadHtmlAsync();

        Assert.Contains("bob", html);
        Assert.Contains("аккаунт удалён", html);
        Assert.Contains("<th scope=\"col\">Очки</th>", html);
        Assert.Contains("<td>Лёгкий</td>", html);
        Assert.Contains("href=\"/Statistics?player=alice&level=Easy\"", html);
        Assert.DoesNotContain("<td>Свой</td>", html);
        Assert.DoesNotContain("@example.test", html);
        Assert.DoesNotContain(seed.Bob, html);

        AssertRedirect(await PostActionAsync(admin, "Restore", seed.Bob), "/AdminUsers");

        html = await (await admin.GetAsync("/Statistics")).ReadHtmlAsync();
        Assert.Contains("<td>Свой</td>", html);
        Assert.Contains("-5…10", html);
        Assert.Contains("bob", html);
        Assert.DoesNotContain("аккаунт удалён", html);
    }

    [Fact]
    public async Task PagerLinks_KeepFilters()
    {
        await using var app = postgres.CreateApp();
        var id = await CreateUserAsync(app, "alice", "alice@example.test");
        for (var i = 0; i <= StatisticsService.PageSize; i++)
        {
            await AddGameAsync(app, id, finishedAt: WholeSecondsNow().AddMinutes(-i - 1));
        }

        var admin = await LoginAdminAsync(app);
        var html = await (await admin.GetAsync("/Statistics?Player=alice&Level=Easy&page=1")).ReadHtmlAsync();

        Assert.Contains("href=\"/Statistics?Player=alice&Level=Easy&page=2\"", html);
    }

    [Fact]
    public async Task Rating_BestScorePerPlayer_EarlierWinsTie_SkipsCustomAndActive()
    {
        await using var app = postgres.CreateApp();
        var now = WholeSecondsNow();
        var alice = await CreateUserAsync(app, "alice", "alice@example.test");
        var bob = await CreateUserAsync(app, "bob", "bob@example.test");
        var carol = await CreateUserAsync(app, "carol", "carol@example.test");
        var dave = await CreateUserAsync(app, "dave", "dave@example.test");

        await AddGameAsync(app, alice, score: 8, finishedAt: now.AddHours(-3));
        await AddGameAsync(app, alice, score: 8, finishedAt: now.AddHours(-1));
        await AddGameAsync(app, alice, score: 2, finishedAt: now.AddMinutes(-30));
        await AddGameAsync(app, bob, score: 8, finishedAt: now.AddHours(-2), reason: GameEndReason.Deleted);
        await AddGameAsync(app, carol, score: 12, finishedAt: now.AddHours(-4));
        await AddGameAsync(app, carol, score: 50, deadline: now.AddMinutes(1));
        await AddGameAsync(app, carol, DifficultyLevel.Custom, score: 100, finishedAt: now.AddHours(-1));
        await AddGameAsync(app, dave, DifficultyLevel.Medium, score: 20, finishedAt: now.AddHours(-1));
        await using (var scope = app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Users
                .Where(u => u.Id == bob)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.DeletedAt, now));
        }

        var easy = await GetRatingAsync(app, DifficultyLevel.Easy);
        var medium = await GetRatingAsync(app, DifficultyLevel.Medium);
        var custom = await GetRatingAsync(app, DifficultyLevel.Custom);

        Assert.Equal(
            [
                (1, "carol", false, 12, now.AddHours(-4), 1),
                (2, "alice", false, 8, now.AddHours(-3), 3),
                (3, "bob", true, 8, now.AddHours(-2), 1),
            ],
            easy.Items.Select(e => (e.Place, e.Nickname, e.IsAccountDeleted, e.BestScore, e.AchievedAt, e.Games)));
        Assert.Equal(["dave"], medium.Items.Select(e => e.Nickname));
        Assert.Empty(custom.Items);
    }

    [Fact]
    public async Task Rating_PlacesContinueOnNextPage()
    {
        await using var app = postgres.CreateApp();
        var now = WholeSecondsNow();
        for (var i = 1; i <= StatisticsService.PageSize + 1; i++)
        {
            var id = await CreateUserAsync(app, $"player{i:D2}", $"player{i}@example.test");
            await AddGameAsync(app, id, score: 100 - i, finishedAt: now.AddMinutes(-i));
        }

        var second = await GetRatingAsync(app, DifficultyLevel.Easy, page: 2);

        Assert.Equal((2, 2), (second.Page, second.TotalPages));
        Assert.Equal([(StatisticsService.PageSize + 1, "player21")], second.Items.Select(e => (e.Place, e.Nickname)));
    }

    [Fact]
    public async Task RatingPage_Access_TabsAndDeletedMark()
    {
        await using var app = postgres.CreateApp();
        var bob = await CreateUserAsync(app, "bob", "bob@example.test");
        await AddGameAsync(app, bob, DifficultyLevel.Hard, score: 9, finishedAt: WholeSecondsNow().AddHours(-1));
        var guest = CreateClient(app);
        var admin = await LoginAdminAsync(app);
        AssertRedirect(await PostActionAsync(admin, "Delete", bob), "/AdminUsers");
        var player = await RegisterPlayerAsync(app);
        AssertRedirect(await BanAsync(admin, (await FindAsync(app, PlayerEmail)).Id, until: null), "/AdminUsers");

        AssertRedirectToLogin(await guest.GetAsync("/Statistics/Rating"));
        AssertRedirect(await player.GetAsync("/Statistics/Rating?level=Custom"), "/Statistics/Rating?level=Easy");
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/Statistics/Rating")).StatusCode);
        var html = await (await player.GetAsync("/Statistics/Rating?level=Hard")).ReadHtmlAsync();

        Assert.Contains("href=\"/Statistics/Rating?level=Expert\"", html);
        Assert.Contains("bob", html);
        Assert.Contains("аккаунт удалён", html);
        Assert.Contains("<td>9</td>", html);
    }

    private static async Task<PagedList<RatingEntry>> GetRatingAsync(
        WebApplicationFactory<Program> app, DifficultyLevel level, int page = 1)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<StatisticsService>().GetRatingAsync(level, page);
    }

    private static (string, bool, int, int, int, int) Row(PlayerTotalsViewModel p) =>
        (p.Nickname, p.IsAccountDeleted, p.Games, p.Solved, p.Mistakes, p.Score);

    private sealed record Seed(DateTimeOffset Now, string Alice, string Bob, string Carol);

    /// <summary>
    /// alice: две завершённые (Лёгкий и Средний) и одна идущая; bob (скрыт): одна завершённая удалением на Лёгком;
    /// carol: завершённая баном на Лёгком и незакрытая истёкшая на «Своём».
    /// </summary>
    private static async Task<Seed> SeedAsync(WebApplicationFactory<Program> app)
    {
        var now = WholeSecondsNow();
        var alice = await CreateUserAsync(app, "alice", "alice@example.test");
        var bob = await CreateUserAsync(app, "bob", "bob@example.test");
        var carol = await CreateUserAsync(app, "carol", "carol@example.test");

        await AddGameAsync(app, alice, solved: 3, mistakes: 1, score: 2, finishedAt: now.AddHours(-2));
        await AddGameAsync(app, alice, DifficultyLevel.Medium, solved: 2, score: 4, finishedAt: now.AddHours(-1));
        await AddGameAsync(app, alice, solved: 7, mistakes: 3, score: 10, deadline: now.AddMinutes(1));
        await AddGameAsync(app, bob, solved: 5, score: 5, finishedAt: now.AddHours(-3), reason: GameEndReason.Deleted);
        await AddGameAsync(app, carol, solved: 1, mistakes: 1, finishedAt: now.AddHours(-4), reason: GameEndReason.Banned);
        await AddGameAsync(app, carol, DifficultyLevel.Custom, solved: 4, mistakes: 2, score: 3, deadline: now.AddMinutes(-10));

        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Users
            .Where(u => u.Id == bob)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.DeletedAt, now.AddHours(-1)));
        return new Seed(now, alice, bob, carol);
    }

    /// <summary>Игра с заданным итогом; без <paramref name="finishedAt"/> — ещё не закрытая.</summary>
    private static async Task AddGameAsync(
        WebApplicationFactory<Program> app,
        string userId,
        DifficultyLevel level = DifficultyLevel.Easy,
        int solved = 0,
        int mistakes = 0,
        int score = 0,
        DateTimeOffset? finishedAt = null,
        DateTimeOffset? deadline = null,
        GameEndReason reason = GameEndReason.TimeExpired)
    {
        var end = finishedAt ?? deadline!.Value;
        var settings = level == DifficultyLevel.Custom
            ? GameSettings.Custom(3, -5, 10, 30, 0, 0, closeNumbers: false)
            : GameSettings.ForLevel(level);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.GameSessions.Add(new GameSession
        {
            UserId = userId,
            Level = settings.Level,
            NumberCount = settings.NumberCount,
            MinNumber = settings.MinNumber,
            MaxNumber = settings.MaxNumber,
            DurationSeconds = settings.DurationSeconds,
            PenaltySeconds = settings.PenaltySeconds,
            BonusSeconds = settings.BonusSeconds,
            CloseNumbers = settings.CloseNumbers,
            Score = score,
            CurrentNumbers = [2, 1],
            StartedAt = end.AddSeconds(-settings.DurationSeconds),
            Deadline = end,
            FinishedAt = finishedAt,
            EndReason = finishedAt is null ? null : reason,
            SolvedCount = solved,
            MistakeCount = mistakes,
        });
        await db.SaveChangesAsync();
    }

    private static async Task<GeneralStatisticsViewModel> GetGeneralAsync(WebApplicationFactory<Program> app, StatisticsQuery query)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<StatisticsService>().GetGeneralAsync(query, 1, 1);
    }

    private static async Task<PersonalStatisticsViewModel> GetPersonalAsync(
        WebApplicationFactory<Program> app, string userId, int page = 1)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<StatisticsService>().GetPersonalAsync(userId, page);
    }

    // PostgreSQL хранит время с точностью до микросекунд: целые секунды сравниваются без потерь.
    private static DateTimeOffset WholeSecondsNow()
    {
        var now = DateTimeOffset.UtcNow;
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
    }
}
