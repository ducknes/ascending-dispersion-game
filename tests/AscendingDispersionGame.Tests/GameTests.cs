using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.Game;
using ascending_dispersion_game.ViewModels.Game;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static AscendingDispersionGame.Tests.AccountTests;
using static AscendingDispersionGame.Tests.AdminUsersTests;

namespace AscendingDispersionGame.Tests;

[Collection(PostgresCollection.Name)]
public partial class GameTests(PostgresFixture postgres)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    [Fact]
    public async Task FullCycle_OnManagedTime()
    {
        var (root, app, clock) = CreateClockedApp();
        await using var _ = root;
        var player = await RegisterPlayerAsync(app);
        var startedAt = clock.Now;

        AssertRedirect(await StartAsync(player, count: 3, max: 10, duration: 30), "/Game");
        var first = await GetPageStateAsync(player);

        Assert.NotNull(first);
        Assert.Equal((3, 10, 30, 0), (first.NumberCount, first.MaxNumber, first.DurationSeconds, first.Version));
        Assert.Equal(3, first.Numbers.Distinct().Count());
        Assert.All(first.Numbers, n => Assert.InRange(n, 1, 10));
        Assert.Equal(startedAt.AddSeconds(30), first.Deadline);
        Assert.Equal(clock.Now, first.ServerTime);

        var correct = await AnswerAsync(player, first, Sorted(first));
        Assert.Equal(AnswerOutcome.Correct, correct.Outcome);
        Assert.Equal((1, 0, 1), (correct.SolvedCount, correct.MistakeCount, correct.Version));
        Assert.Equal(3, correct.Numbers.Distinct().Count());

        // Обновление страницы возвращает ту же игру и тот же набор.
        var refreshed = await GetPageStateAsync(player);
        Assert.NotNull(refreshed);
        Assert.Equal(first.SessionId, refreshed.SessionId);
        Assert.Equal(correct.Numbers, refreshed.Numbers);
        Assert.Equal(1, refreshed.Version);

        var wrong = await AnswerAsync(player, refreshed, Sorted(refreshed).Reverse().ToArray());
        Assert.Equal(AnswerOutcome.WrongOrder, wrong.Outcome);
        Assert.Equal((1, 1, 2), (wrong.SolvedCount, wrong.MistakeCount, wrong.Version));
        Assert.Equal(first.Deadline.AddSeconds(-5), wrong.Deadline);
        Assert.Equal(refreshed.Numbers, wrong.Numbers);
        Assert.False(wrong.IsFinished);

        clock.Now = wrong.Deadline;
        var late = await AnswerAsync(player, wrong, Sorted(wrong));

        Assert.Equal(AnswerOutcome.Finished, late.Outcome);
        Assert.True(late.IsFinished);
        Assert.Equal(GameEndReason.TimeExpired, late.EndReason);
        Assert.Equal((1, 1), (late.SolvedCount, late.MistakeCount));
        Assert.Empty(late.Numbers);
        Assert.Null(await GetPageStateAsync(player));
        var final = await GetStateAsync(player, first.SessionId);
        Assert.True(final.IsFinished);
        Assert.Equal(1, final.SolvedCount);
    }

    [Fact]
    public async Task MediumLevel_ScoresBonusAndPenalty()
    {
        var (root, app, clock) = CreateClockedApp();
        await using var _ = root;
        var player = await RegisterPlayerAsync(app);
        var startedAt = clock.Now;

        AssertRedirect(
            await player.SubmitFormAsync("/Game", new Dictionary<string, string> { ["Level"] = nameof(DifficultyLevel.Medium) }, "/Game/Start"),
            "/Game");
        var first = (await GetPageStateAsync(player))!;
        Assert.Equal((DifficultyLevel.Medium, "Средний", 6, 1, 50), (first.Level, first.LevelName, first.NumberCount, first.MinNumber, first.MaxNumber));
        Assert.Equal((90, 5, 2, false, 0), (first.DurationSeconds, first.PenaltySeconds, first.BonusSeconds, first.CloseNumbers, first.Score));

        // Сдвиг часов, чтобы бонус не упёрся в предел «не больше стартовой длительности».
        clock.Now = clock.Now.AddSeconds(10);
        var correct = await AnswerAsync(player, first, Sorted(first));
        Assert.Equal(12, correct.Score);
        Assert.Equal(startedAt.AddSeconds(92), correct.Deadline);

        var wrong = await AnswerAsync(player, correct, Sorted(correct).Reverse().ToArray());
        Assert.Equal(10, wrong.Score);
        Assert.Equal(startedAt.AddSeconds(87), wrong.Deadline);
        Assert.Equal(10, Assert.Single(await ListSessionsAsync(app)).Score);
    }

    [Fact]
    public async Task InvalidCustomSettings_ShowFormErrorAndDoNotCreateGame()
    {
        await using var app = postgres.CreateApp();
        var player = await RegisterPlayerAsync(app);

        var response = await StartAsync(player, count: 5, max: 4);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("В диапазоне не хватает уникальных чисел для такого количества.", await response.ReadHtmlAsync());
        Assert.Empty(await ListSessionsAsync(app));
    }

    [Fact]
    public async Task RepeatedOrStaleAnswer_ChangesNothing()
    {
        await using var app = postgres.CreateApp();
        var player = await RegisterPlayerAsync(app);
        await StartAsync(player);
        var state = (await GetPageStateAsync(player))!;

        Assert.Equal(AnswerOutcome.Correct, (await AnswerAsync(player, state, Sorted(state))).Outcome);
        // Повтор после потерянного ответа: та же версия и та же расстановка.
        var repeated = await AnswerAsync(player, state, Sorted(state));
        var staleWrong = await AnswerAsync(player, state, Sorted(state).Reverse().ToArray());

        Assert.Equal(AnswerOutcome.Stale, repeated.Outcome);
        Assert.Equal(AnswerOutcome.Stale, staleWrong.Outcome);
        Assert.Equal((1, 0, 1), (staleWrong.SolvedCount, staleWrong.MistakeCount, staleWrong.Version));
        Assert.Equal(state.Deadline, staleWrong.Deadline);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("duplicate")]
    [InlineData("foreign")]
    [InlineData("null")]
    public async Task InvalidComposition_IsRejectedWithoutPenalty(string kind)
    {
        await using var app = postgres.CreateApp();
        var player = await RegisterPlayerAsync(app);
        await StartAsync(player);
        var state = (await GetPageStateAsync(player))!;
        var sorted = Sorted(state);
        int[]? arrangement = kind switch
        {
            "missing" => sorted[1..],
            "duplicate" => [sorted[0], .. sorted[..^1]],
            "foreign" => [.. sorted[..^1], 1000],
            _ => null,
        };

        var response = await PostAnswerAsync(player, state.SessionId, state.Version, arrangement);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var after = await GetStateAsync(player, state.SessionId);
        Assert.Equal((0, 0, 0), (after.SolvedCount, after.MistakeCount, after.Version));
        Assert.Equal(state.Deadline, after.Deadline);
        Assert.Equal(state.Numbers, after.Numbers);
    }

    [Fact]
    public async Task SecondStart_ReturnsRunningGameWithItsSettings()
    {
        await using var app = postgres.CreateApp();
        var player = await RegisterPlayerAsync(app);
        await StartAsync(player, count: 3, max: 10, duration: 30);
        var first = (await GetPageStateAsync(player))!;

        AssertRedirect(await StartAsync(player, count: 10, max: 999, duration: 120), "/Game");

        var second = (await GetPageStateAsync(player))!;
        Assert.Equal(first.SessionId, second.SessionId);
        Assert.Equal((3, 10, 30), (second.NumberCount, second.MaxNumber, second.DurationSeconds));
        Assert.Single(await ListSessionsAsync(app));
    }

    [Fact]
    public async Task PlayPage_LoadsBoardAssetsAndRequestUrls()
    {
        await using var app = postgres.CreateApp();
        var player = await RegisterPlayerAsync(app);
        await StartAsync(player);
        var state = (await GetPageStateAsync(player))!;

        var html = await (await player.GetAsync("/Game")).Content.ReadAsStringAsync();

        Assert.Contains("data-answer-url=\"/Game/Answer\"", html);
        Assert.Contains($"data-state-url=\"/Game/State/{state.SessionId}\"", html);
        foreach (var asset in new[] { "/js/game.js", "/css/game.css" })
        {
            Assert.Contains(asset, html);
            Assert.Equal(HttpStatusCode.OK, (await player.GetAsync(asset)).StatusCode);
        }
    }

    [Fact]
    public async Task ExpiredGame_IsClosedAtDeadline_WhenFoundLater()
    {
        var (root, app, clock) = CreateClockedApp();
        await using var _ = root;
        var admin = await LoginAdminAsync(app);
        var player = await RegisterPlayerAsync(app);
        await StartAsync(player, duration: 30);
        var expired = (await GetPageStateAsync(player))!;

        clock.Now = clock.Now.AddMinutes(10);
        // Бан после дедлайна не меняет причину: игра уже закончилась по времени.
        AssertRedirect(await BanAsync(admin, (await FindAsync(app, PlayerEmail)).Id, until: null), "/AdminUsers");

        var session = Assert.Single(await ListSessionsAsync(app));
        Assert.Equal(expired.Deadline, session.FinishedAt);
        Assert.Equal(GameEndReason.TimeExpired, session.EndReason);
    }

    [Fact]
    public async Task StartAfterExpiry_ClosesOldGameAndStartsNew()
    {
        var (root, app, clock) = CreateClockedApp();
        await using var _ = root;
        var player = await RegisterPlayerAsync(app);
        await StartAsync(player, duration: 30);
        var old = (await GetPageStateAsync(player))!;
        clock.Now = clock.Now.AddSeconds(31);

        await StartAsync(player, duration: 60);

        var current = (await GetPageStateAsync(player))!;
        Assert.NotEqual(old.SessionId, current.SessionId);
        Assert.Equal(60, current.DurationSeconds);
        var closed = (await ListSessionsAsync(app)).Single(s => s.Id == old.SessionId);
        Assert.Equal(old.Deadline, closed.FinishedAt);
        Assert.Equal(GameEndReason.TimeExpired, closed.EndReason);
    }

    [Fact]
    public async Task PenaltyExhaustingTime_EndsGameAtOnce()
    {
        var (root, app, clock) = CreateClockedApp();
        await using var _ = root;
        var player = await RegisterPlayerAsync(app);
        await StartAsync(player, duration: 30);
        var state = (await GetPageStateAsync(player))!;
        clock.Now = clock.Now.AddSeconds(27);

        var wrong = await AnswerAsync(player, state, Sorted(state).Reverse().ToArray());

        Assert.Equal(AnswerOutcome.WrongOrder, wrong.Outcome);
        Assert.True(wrong.IsFinished);
        Assert.Equal(GameEndReason.TimeExpired, wrong.EndReason);
        Assert.Equal(1, wrong.MistakeCount);
        Assert.Null(await GetPageStateAsync(player));
    }

    [Fact]
    public async Task GuestAndAdmin_CannotPlay()
    {
        await using var app = postgres.CreateApp();
        var admin = await LoginAdminAsync(app);

        AssertRedirectToLogin(await CreateClient(app).GetAsync("/Game"));
        AssertAccessDenied(await admin.GetAsync("/Game"));
        AssertAccessDenied(await admin.SubmitFormAsync("/", StartFields(), "/Game/Start"));
        Assert.Empty(await ListSessionsAsync(app));
    }

    [Fact]
    public async Task Ban_EndsActiveGame_UnbanAllowsNewGame()
    {
        await using var app = postgres.CreateApp();
        var admin = await LoginAdminAsync(app);
        var player = await RegisterPlayerAsync(app);
        var id = (await FindAsync(app, PlayerEmail)).Id;
        await StartAsync(player);
        var state = (await GetPageStateAsync(player))!;

        AssertRedirect(await BanAsync(admin, id, until: null), "/AdminUsers");

        var answer = await AnswerAsync(player, state, Sorted(state));
        Assert.Equal(AnswerOutcome.Finished, answer.Outcome);
        Assert.Equal(GameEndReason.Banned, answer.EndReason);
        Assert.Equal(0, answer.SolvedCount);
        var refused = await StartAsync(player);
        Assert.Equal(HttpStatusCode.OK, refused.StatusCode);
        Assert.Contains("Игра недоступна", await refused.ReadHtmlAsync());
        Assert.Single(await ListSessionsAsync(app));

        AssertRedirect(await PostActionAsync(admin, "Unban", id), "/AdminUsers");
        AssertRedirect(await StartAsync(player), "/Game");

        var next = (await GetPageStateAsync(player))!;
        Assert.NotEqual(state.SessionId, next.SessionId);
    }

    [Fact]
    public async Task BannedPlayer_SeesWarningAndDisabledStart()
    {
        await using var app = postgres.CreateApp();
        var admin = await LoginAdminAsync(app);
        var player = await RegisterPlayerAsync(app);
        var id = (await FindAsync(app, PlayerEmail)).Id;
        Assert.DoesNotContain("alert-warning", await (await player.GetAsync("/Game")).ReadHtmlAsync());

        AssertRedirect(await BanAsync(admin, id, until: null), "/AdminUsers");

        var html = await (await player.GetAsync("/Game")).ReadHtmlAsync();
        Assert.Contains("Игра недоступна", html);
        Assert.Contains("Бессрочно", html);
        Assert.Contains(BanReason, html);
        Assert.Matches("<button[^>]*disabled[^>]*>Начать</button>", html);
    }

    [Fact]
    public async Task Delete_EndsActiveGame_RestoreDoesNotResumeIt()
    {
        await using var app = postgres.CreateApp();
        var admin = await LoginAdminAsync(app);
        var player = await RegisterPlayerAsync(app);
        var id = (await FindAsync(app, PlayerEmail)).Id;
        await StartAsync(player);

        AssertRedirect(await PostActionAsync(admin, "Delete", id), "/AdminUsers");

        Assert.Equal(GameEndReason.Deleted, Assert.Single(await ListSessionsAsync(app)).EndReason);
        AssertRedirectToLogin(await player.GetAsync("/Game"));

        AssertRedirect(await PostActionAsync(admin, "Restore", id), "/AdminUsers");
        AssertRedirect(await LoginAsync(player, PlayerEmail, Password), "/");
        Assert.Null(await GetPageStateAsync(player));
    }

    [Fact]
    public async Task ForeignSession_IsNotFound()
    {
        await using var app = postgres.CreateApp();
        var owner = await RegisterPlayerAsync(app);
        var other = CreateClient(app);
        AssertRedirect(await RegisterAsync(other, "other", "other@example.test"), "/Account");
        await StartAsync(owner);
        var state = (await GetPageStateAsync(owner))!;

        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/Game/State/{state.SessionId}")).StatusCode);
        var answer = await PostAnswerAsync(other, state.SessionId, state.Version, Sorted(state));
        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);

        var after = await GetStateAsync(owner, state.SessionId);
        Assert.Equal((0, 0), (after.SolvedCount, after.Version));
    }

    [Fact]
    public async Task ParallelStarts_CreateOneGame()
    {
        await using var app = postgres.CreateApp();
        var player = await RegisterPlayerAsync(app);

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => StartAsync(player)));

        Assert.All(responses, r => AssertRedirect(r, "/Game"));
        Assert.Single(await ListSessionsAsync(app));
    }

    [Fact]
    public async Task ParallelSameAnswer_CountsOnce()
    {
        await using var app = postgres.CreateApp();
        var player = await RegisterPlayerAsync(app);
        await StartAsync(player);
        var state = (await GetPageStateAsync(player))!;

        var answers = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => AnswerAsync(player, state, Sorted(state))));

        Assert.Single(answers, a => a.Outcome == AnswerOutcome.Correct);
        Assert.All(answers.Where(a => a.Outcome != AnswerOutcome.Correct), a => Assert.Equal(AnswerOutcome.Stale, a.Outcome));
        Assert.Equal(1, Assert.Single(await ListSessionsAsync(app)).SolvedCount);
    }

    [Fact]
    public async Task AnswerRacingBan_EndsConsistently()
    {
        await using var app = postgres.CreateApp();
        var admin = await LoginAdminAsync(app);
        var player = await RegisterPlayerAsync(app);
        var id = (await FindAsync(app, PlayerEmail)).Id;
        await StartAsync(player);
        var state = (await GetPageStateAsync(player))!;
        var token = await player.GetAntiforgeryTokenAsync("/Game");

        var answerTask = PostAnswerAsync(player, state.SessionId, state.Version, Sorted(state), token);
        var banTask = BanAsync(admin, id, until: null);
        await Task.WhenAll(answerTask, banTask);

        AssertRedirect(await banTask, "/AdminUsers");
        var answerResponse = await answerTask;
        Assert.Equal(HttpStatusCode.OK, answerResponse.StatusCode);
        var answer = (await answerResponse.Content.ReadFromJsonAsync<GameStateViewModel>(Json))!;
        var session = Assert.Single(await ListSessionsAsync(app));
        Assert.Equal(GameEndReason.Banned, session.EndReason);
        // Ответ засчитан, только если обработан до бана.
        Assert.Equal(answer.Outcome == AnswerOutcome.Correct ? 1 : 0, session.SolvedCount);
    }

    private (WebApplicationFactory<Program> Root, WebApplicationFactory<Program> App, ManualTimeProvider Clock) CreateClockedApp()
    {
        // Целые секунды: PostgreSQL хранит время с точностью до микросекунд, сравнения должны быть точными.
        var clock = new ManualTimeProvider(DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
        var root = postgres.CreateApp();
        var app = root.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(clock)));
        return (root, app, clock);
    }

    private static Dictionary<string, string> StartFields(int count = 5, int max = 25, int duration = 60) => new()
    {
        ["Level"] = nameof(DifficultyLevel.Custom),
        ["Custom.NumberCount"] = count.ToString(),
        ["Custom.MinNumber"] = "1",
        ["Custom.MaxNumber"] = max.ToString(),
        ["Custom.DurationSeconds"] = duration.ToString(),
        ["Custom.PenaltySeconds"] = "5",
        ["Custom.BonusSeconds"] = "0",
    };

    private static Task<HttpResponseMessage> StartAsync(HttpClient client, int count = 5, int max = 25, int duration = 60) =>
        client.SubmitFormAsync("/Game", StartFields(count, max, duration), "/Game/Start");

    /// <summary>Состояние со страницы /Game или <c>null</c>, если показана форма новой игры.</summary>
    private static async Task<GameStateViewModel?> GetPageStateAsync(HttpClient client)
    {
        var page = await client.GetAsync("/Game");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var match = StateScript().Match(await page.Content.ReadAsStringAsync());
        return match.Success ? JsonSerializer.Deserialize<GameStateViewModel>(match.Groups[1].Value, Json) : null;
    }

    private static async Task<GameStateViewModel> GetStateAsync(HttpClient client, Guid sessionId) =>
        (await client.GetFromJsonAsync<GameStateViewModel>($"/Game/State/{sessionId}", Json))!;

    private static async Task<GameStateViewModel> AnswerAsync(HttpClient client, GameStateViewModel state, int[] arrangement)
    {
        var response = await PostAnswerAsync(client, state.SessionId, state.Version, arrangement);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GameStateViewModel>(Json))!;
    }

    private static async Task<HttpResponseMessage> PostAnswerAsync(
        HttpClient client, Guid sessionId, int version, int[]? arrangement, string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/Game/Answer")
        {
            Content = JsonContent.Create(new { sessionId, expectedVersion = version, arrangement }),
        };
        request.Headers.Add("RequestVerificationToken", token ?? await client.GetAntiforgeryTokenAsync("/Game"));
        return await client.SendAsync(request);
    }

    private static int[] Sorted(GameStateViewModel state) => state.Numbers.Order().ToArray();

    private static async Task<List<GameSession>> ListSessionsAsync(WebApplicationFactory<Program> app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().GameSessions.AsNoTracking().ToListAsync();
    }

    [GeneratedRegex("""<script type="application/json" id="game-state">(.*?)</script>""", RegexOptions.Singleline)]
    private static partial Regex StateScript();
}
