using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.Statistics;
using ascending_dispersion_game.ViewModels.Statistics;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ascending_dispersion_game.Services;

/// <summary>
/// Личная и общая статистика по завершённым играм. Активная игра с прошедшим дедлайном считается
/// завершённой по времени, даже если её ещё никто не закрыл: финализация ленивая, а статистика только читает.
/// </summary>
public class StatisticsService(ApplicationDbContext db, TimeProvider time, ILookupNormalizer normalizer)
{
    public const int PageSize = 20;

    public async Task<PersonalStatisticsViewModel> GetPersonalAsync(string userId, int page)
    {
        var mine = Completed().Where(s => s.UserId == userId);
        var totals = await Totals(mine).SingleOrDefaultAsync();
        return new PersonalStatisticsViewModel
        {
            Games = totals?.Games ?? 0,
            Solved = totals?.Solved ?? 0,
            Mistakes = totals?.Mistakes ?? 0,
            Score = totals?.Score ?? 0,
            History = await ToPageAsync(History(mine), page),
        };
    }

    public async Task<GeneralStatisticsViewModel> GetGeneralAsync(StatisticsQuery query, int playersPage, int page)
    {
        var games = Completed();
        if (!string.IsNullOrWhiteSpace(query.Player))
        {
            var name = normalizer.NormalizeName(query.Player.Trim());
            games = games.Where(s => s.User.NormalizedUserName == name);
        }

        if (query.Level is { } level)
        {
            games = games.Where(s => s.Level == level);
        }

        return new GeneralStatisticsViewModel
        {
            Filter = query,
            Players = await ToPageAsync(Totals(games), playersPage),
            History = await ToPageAsync(History(games), page),
        };
    }

    /// <summary>
    /// Лучший счёт каждого игрока за одну игру на готовом уровне; при равенстве выше тот, кто набрал его раньше.
    /// «Свой» уровень в рейтинг не входит.
    /// </summary>
    public async Task<PagedList<RatingEntry>> GetRatingAsync(DifficultyLevel level, int page)
    {
        if (level == DifficultyLevel.Custom)
        {
            return new PagedList<RatingEntry> { Page = 1, TotalPages = 1 };
        }

        // EF Core не переводит «самую раннюю игру с лучшим счётом» в один запрос, поэтому SQL написан руками.
        // Условие завершённости повторяет Completed(); AchievedAt — первый элемент массива, упорядоченного по счёту и времени.
        var now = time.GetUtcNow();
        var rows = db.Database.SqlQuery<RatingEntry>($"""
            SELECT
                ROW_NUMBER() OVER (ORDER BY b."BestScore" DESC, b."AchievedAt", u."NormalizedUserName")::int AS "Place",
                u."UserName" AS "Nickname",
                u."DeletedAt" IS NOT NULL AS "IsAccountDeleted",
                b."BestScore",
                b."AchievedAt",
                b."Games"
            FROM (
                SELECT
                    "UserId",
                    MAX("Score") AS "BestScore",
                    (ARRAY_AGG(COALESCE("FinishedAt", "Deadline") ORDER BY "Score" DESC, COALESCE("FinishedAt", "Deadline")))[1] AS "AchievedAt",
                    COUNT(*)::int AS "Games"
                FROM "GameSessions"
                WHERE "Level" = {(int)level} AND ("FinishedAt" IS NOT NULL OR "Deadline" <= {now})
                GROUP BY "UserId"
            ) AS b
            JOIN "AspNetUsers" AS u ON u."Id" = b."UserId"
            """);

        return await ToPageAsync(rows.OrderBy(e => e.Place), page);
    }

    private IQueryable<GameSession> Completed()
    {
        var now = time.GetUtcNow();
        return db.GameSessions.Where(s => s.FinishedAt != null || s.Deadline <= now);
    }

    // Единого рейтинга нет, поэтому игроки идут по нику; ник уникален, порядок устойчив.
    private static IQueryable<PlayerTotalsViewModel> Totals(IQueryable<GameSession> games) =>
        games
            .GroupBy(s => new { s.UserId, s.User.NormalizedUserName, s.User.UserName, Deleted = s.User.DeletedAt != null })
            .OrderBy(g => g.Key.NormalizedUserName)
            .Select(g => new PlayerTotalsViewModel
            {
                Nickname = g.Key.UserName!,
                IsAccountDeleted = g.Key.Deleted,
                Games = g.Count(),
                Solved = g.Sum(s => s.SolvedCount),
                Mistakes = g.Sum(s => s.MistakeCount),
                Score = g.Sum(s => s.Score),
            });

    // Незакрытая истёкшая игра закончилась в момент дедлайна и по времени — как её закроет GameService.
    private static IQueryable<GameHistoryItemViewModel> History(IQueryable<GameSession> games) =>
        games
            .OrderByDescending(s => s.FinishedAt ?? s.Deadline)
            .ThenByDescending(s => s.Id)
            .Select(s => new GameHistoryItemViewModel
            {
                Nickname = s.User.UserName!,
                IsAccountDeleted = s.User.DeletedAt != null,
                Level = s.Level,
                NumberCount = s.NumberCount,
                MinNumber = s.MinNumber,
                MaxNumber = s.MaxNumber,
                DurationSeconds = s.DurationSeconds,
                StartedAt = s.StartedAt,
                FinishedAt = s.FinishedAt ?? s.Deadline,
                EndReason = s.EndReason ?? GameEndReason.TimeExpired,
                SolvedCount = s.SolvedCount,
                MistakeCount = s.MistakeCount,
                Score = s.Score,
            });

    /// <summary>Номер страницы зажимается в допустимые границы, как в ленте новостей.</summary>
    private static async Task<PagedList<T>> ToPageAsync<T>(IQueryable<T> ordered, int page)
    {
        var total = await ordered.CountAsync();
        var totalPages = Math.Max(1, (total + PageSize - 1) / PageSize);
        page = Math.Clamp(page, 1, totalPages);
        var items = await ordered.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();
        return new PagedList<T> { Items = items, Page = page, TotalPages = totalPages };
    }
}
