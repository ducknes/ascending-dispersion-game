using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
using Microsoft.EntityFrameworkCore;

namespace ascending_dispersion_game.Services.Game;

public interface IGameService
{
    /// <summary>Активная игра пользователя или <c>null</c>, если её нет или она только что завершилась.</summary>
    Task<GameState?> GetActiveAsync(string userId);

    /// <summary>
    /// Для страницы старта: можно ли играть сейчас. Без блокировки — окончательно бан проверяет <see cref="StartAsync"/>.
    /// </summary>
    Task<PlayAvailability> GetPlayAvailabilityAsync(string userId);

    /// <summary>
    /// Начинает игру либо возвращает уже идущую (её настройки не меняются).
    /// <c>null</c> — играть нельзя: бан действует или аккаунт скрыт.
    /// </summary>
    Task<GameState?> StartAsync(string userId, GameSettings settings);

    /// <summary>Состояние своей игры, в том числе завершённой; <c>null</c> для чужой или неизвестной.</summary>
    Task<GameState?> GetStateAsync(string userId, Guid sessionId);

    /// <summary>
    /// Проверка расстановки. Засчитывается только для активной игры с совпавшей версией;
    /// иначе возвращается актуальное состояние без начислений. <c>null</c> — чужая или неизвестная сессия.
    /// </summary>
    Task<GameState?> AnswerAsync(string userId, AnswerCommand command);
}

/// <summary>
/// Игровые сессии. Каждое действие — короткая транзакция с блокировками <see cref="GameSessionStore"/>.
/// Истёкшая игра закрывается лениво при ближайшем обращении; фоновых таймеров нет.
/// </summary>
public class GameService(ApplicationDbContext db, GameSessionStore store, IPuzzleGenerator generator, TimeProvider time)
    : IGameService
{
    public Task<GameState?> GetActiveAsync(string userId) =>
        InUserLockAsync(userId, async (user, now) =>
            await store.LockActiveSessionAsync(userId) is { } session && !FinishIfOver(session, user, now)
                ? ToState(session, now)
                : null);

    public async Task<PlayAvailability> GetPlayAvailabilityAsync(string userId)
    {
        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
        return user.DeletedAt is null && !user.IsBanActive(time.GetUtcNow())
            ? new PlayAvailability(true, null, null)
            : new PlayAvailability(false, user.BannedUntil, user.BanReason);
    }

    public Task<GameState?> StartAsync(string userId, GameSettings settings) =>
        InUserLockAsync(userId, async (user, now) =>
        {
            if (await store.LockActiveSessionAsync(userId) is { } active)
            {
                if (!FinishIfOver(active, user, now))
                {
                    return ToState(active, now);
                }

                // Освобождаем частичный уникальный индекс активной игры до вставки новой.
                await db.SaveChangesAsync();
            }

            if (user.DeletedAt is not null || user.IsBanActive(now))
            {
                return null;
            }

            var session = new GameSession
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
                CurrentNumbers = generator.Generate(settings),
                StartedAt = now,
                Deadline = now.AddSeconds(settings.DurationSeconds),
            };
            db.GameSessions.Add(session);
            return ToState(session, now);
        });

    public Task<GameState?> GetStateAsync(string userId, Guid sessionId) =>
        InUserLockAsync(userId, async (user, now) =>
        {
            if (await store.LockSessionAsync(userId, sessionId) is not { } session)
            {
                return null;
            }

            FinishIfOver(session, user, now);
            return ToState(session, now);
        });

    public Task<GameState?> AnswerAsync(string userId, AnswerCommand command) =>
        InUserLockAsync(userId, async (user, now) =>
        {
            if (await store.LockSessionAsync(userId, command.SessionId) is not { } session)
            {
                return null;
            }

            if (FinishIfOver(session, user, now))
            {
                return ToState(session, now, AnswerOutcome.Finished);
            }

            if (session.Version != command.ExpectedVersion)
            {
                return ToState(session, now, AnswerOutcome.Stale);
            }

            var settings = session.ToSettings();
            var check = GameRules.Check(session.CurrentNumbers, command.Arrangement);
            switch (check)
            {
                case AnswerCheck.Correct:
                    session.SolvedCount++;
                    session.Score += GameRules.PointsForCorrect(settings);
                    session.Deadline = GameRules.ApplyBonus(session.Deadline, now, settings);
                    session.CurrentNumbers = generator.Generate(settings);
                    session.Version++;
                    return ToState(session, now, AnswerOutcome.Correct);
                case AnswerCheck.WrongOrder:
                    session.MistakeCount++;
                    session.Score = GameRules.ApplyMistake(session.Score, settings);
                    session.Deadline = GameRules.ApplyPenalty(session.Deadline, settings);
                    session.Version++;
                    // Штраф, исчерпавший время, завершает игру сразу.
                    if (now >= session.Deadline)
                    {
                        Finish(session, GameEndReason.TimeExpired, now);
                    }

                    return ToState(session, now, AnswerOutcome.WrongOrder);
                default:
                    return ToState(session, now, AnswerOutcome.InvalidComposition);
            }
        });

    /// <summary>
    /// Закрывает игру, если её время вышло или игрок больше не может играть. Истёкшая игра
    /// заканчивается в момент дедлайна, даже если обнаружена позже. <c>true</c> — игра завершена.
    /// </summary>
    private static bool FinishIfOver(GameSession session, ApplicationUser user, DateTimeOffset now)
    {
        if (session.FinishedAt is not null)
        {
            return true;
        }

        if (now >= session.Deadline)
        {
            Finish(session, GameEndReason.TimeExpired, session.Deadline);
        }
        else if (user.DeletedAt is not null)
        {
            Finish(session, GameEndReason.Deleted, now);
        }
        else if (user.IsBanActive(now))
        {
            Finish(session, GameEndReason.Banned, now);
        }

        return session.FinishedAt is not null;
    }

    private static void Finish(GameSession session, GameEndReason reason, DateTimeOffset at)
    {
        session.FinishedAt = at;
        session.EndReason = reason;
    }

    private static GameState ToState(GameSession session, DateTimeOffset now, AnswerOutcome? outcome = null) =>
        new(
            SessionId: session.Id,
            Version: session.Version,
            Level: session.Level,
            LevelName: DifficultyPresets.DisplayName(session.Level),
            NumberCount: session.NumberCount,
            MinNumber: session.MinNumber,
            MaxNumber: session.MaxNumber,
            DurationSeconds: session.DurationSeconds,
            PenaltySeconds: session.PenaltySeconds,
            BonusSeconds: session.BonusSeconds,
            CloseNumbers: session.CloseNumbers,
            Numbers: session.FinishedAt is null ? session.CurrentNumbers : [],
            SolvedCount: session.SolvedCount,
            MistakeCount: session.MistakeCount,
            Score: session.Score,
            ServerTime: now,
            Deadline: session.Deadline,
            IsFinished: session.FinishedAt is not null,
            EndReason: session.EndReason,
            Outcome: outcome);

    // Время берётся после получения блокировки: ожидание другой транзакции не должно «отматывать» часы.
    private async Task<T?> InUserLockAsync<T>(string userId, Func<ApplicationUser, DateTimeOffset, Task<T?>> action)
        where T : class
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var user = await store.LockUserAsync(userId)
            ?? throw new InvalidOperationException("Аккаунт текущего пользователя не найден.");
        var result = await action(user, time.GetUtcNow());
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return result;
    }
}
