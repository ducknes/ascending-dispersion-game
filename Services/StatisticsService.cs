using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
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
            History = await ToPageAsync(History(mine), page),
        };
    }

    public async Task<GeneralStatisticsViewModel> GetGeneralAsync(StatisticsFilter filter, int playersPage, int page)
    {
        var games = Completed();
        if (!string.IsNullOrWhiteSpace(filter.Player))
        {
            var name = normalizer.NormalizeName(filter.Player.Trim());
            games = games.Where(s => s.User.NormalizedUserName == name);
        }

        if (filter.NumberCount is { } count)
        {
            games = games.Where(s => s.NumberCount == count);
        }

        if (filter.MaxNumber is { } max)
        {
            games = games.Where(s => s.MaxNumber == max);
        }

        if (filter.DurationSeconds is { } duration)
        {
            games = games.Where(s => s.DurationSeconds == duration);
        }

        return new GeneralStatisticsViewModel
        {
            Filter = filter,
            Players = await ToPageAsync(Totals(games), playersPage),
            History = await ToPageAsync(History(games), page),
        };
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
                NumberCount = s.NumberCount,
                MaxNumber = s.MaxNumber,
                DurationSeconds = s.DurationSeconds,
                StartedAt = s.StartedAt,
                FinishedAt = s.FinishedAt ?? s.Deadline,
                EndReason = s.EndReason ?? GameEndReason.TimeExpired,
                SolvedCount = s.SolvedCount,
                MistakeCount = s.MistakeCount,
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
