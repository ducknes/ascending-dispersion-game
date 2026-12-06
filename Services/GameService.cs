using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.ViewModels.Game;
using Microsoft.EntityFrameworkCore;

namespace ascending_dispersion_game.Services;

/// <summary>
/// Игровые сессии. Каждое действие — короткая транзакция с блокировками строк в едином порядке
/// «пользователь → сессия» (так же блокируют бан и удаление), поэтому параллельные вкладки, повторы
/// запросов и бан во время ответа выполняются по очереди без взаимоблокировок.
/// Истёкшая игра закрывается лениво при ближайшем обращении; фоновых таймеров нет.
/// </summary>
public class GameService(ApplicationDbContext db, TimeProvider time)
{
    /// <summary>Активная игра пользователя или <c>null</c>, если её нет или она только что завершилась.</summary>
    public Task<GameStateViewModel?> GetActiveAsync(string userId) =>
        InUserLockAsync(userId, async (user, now) =>
            await LockActiveSessionAsync(userId) is { } session && !FinishIfOver(session, user, now)
                ? ToState(session, now)
                : null);

    /// <summary>
    /// Начинает игру либо возвращает уже идущую (её настройки не меняются).
    /// <c>null</c> — играть нельзя: бан действует или аккаунт скрыт.
    /// </summary>
    public Task<GameStateViewModel?> StartAsync(string userId, GameSettings settings) =>
        InUserLockAsync(userId, async (user, now) =>
        {
            if (await LockActiveSessionAsync(userId) is { } active)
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
                NumberCount = settings.NumberCount,
                MaxNumber = settings.MaxNumber,
                DurationSeconds = settings.DurationSeconds,
                CurrentNumbers = PuzzleGenerator.Generate(settings),
                StartedAt = now,
                Deadline = now.AddSeconds(settings.DurationSeconds),
            };
            db.GameSessions.Add(session);
            return ToState(session, now);
        });

    /// <summary>Состояние своей игры, в том числе завершённой; <c>null</c> для чужой или неизвестной.</summary>
    public Task<GameStateViewModel?> GetStateAsync(string userId, Guid sessionId) =>
        InUserLockAsync(userId, async (user, now) =>
        {
            if (await LockSessionAsync(userId, sessionId) is not { } session)
            {
                return null;
            }

            FinishIfOver(session, user, now);
            return ToState(session, now);
        });

    /// <summary>
    /// Проверка расстановки. Засчитывается только для активной игры с совпавшей версией;
    /// иначе возвращается актуальное состояние без начислений. <c>null</c> — чужая или неизвестная сессия.
    /// </summary>
    public Task<GameStateViewModel?> AnswerAsync(string userId, AnswerInputModel input) =>
        InUserLockAsync(userId, async (user, now) =>
        {
            if (await LockSessionAsync(userId, input.SessionId) is not { } session)
            {
                return null;
            }

            if (FinishIfOver(session, user, now))
            {
                return ToState(session, now, AnswerOutcome.Finished);
            }

            if (session.Version != input.ExpectedVersion)
            {
                return ToState(session, now, AnswerOutcome.Stale);
            }

            var check = GameRules.Check(session.CurrentNumbers, input.Arrangement);
            switch (check)
            {
                case AnswerCheck.Correct:
                    session.SolvedCount++;
                    session.CurrentNumbers = PuzzleGenerator.Generate(
                        new GameSettings(session.NumberCount, session.MaxNumber, session.DurationSeconds));
                    session.Version++;
                    return ToState(session, now, AnswerOutcome.Correct);
                case AnswerCheck.WrongOrder:
                    session.MistakeCount++;
                    session.Deadline -= GameRules.MistakePenalty;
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
    /// Блокирует строку пользователя до конца текущей транзакции — первый шаг порядка «пользователь → сессия».
    /// Данные читаются из БД заново, мимо уже отслеживаемых сущностей.
    /// </summary>
    public async Task<ApplicationUser?> LockUserAsync(string userId) =>
        (await db.Users
            .FromSql($"""SELECT * FROM "AspNetUsers" WHERE "Id" = {userId} FOR UPDATE""")
            .AsNoTracking()
            .ToListAsync())
        .SingleOrDefault();

    /// <summary>
    /// Завершает активную игру после бана или удаления <paramref name="user"/>. Вызывать в транзакции
    /// после <see cref="LockUserAsync"/> и изменения пользователя.
    /// </summary>
    public async Task EndActiveAsync(ApplicationUser user)
    {
        if (await LockActiveSessionAsync(user.Id) is { } session && FinishIfOver(session, user, time.GetUtcNow()))
        {
            await db.SaveChangesAsync();
        }
    }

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

    private static GameStateViewModel ToState(GameSession session, DateTimeOffset now, AnswerOutcome? outcome = null) =>
        new()
        {
            SessionId = session.Id,
            Version = session.Version,
            NumberCount = session.NumberCount,
            MaxNumber = session.MaxNumber,
            DurationSeconds = session.DurationSeconds,
            Numbers = session.FinishedAt is null ? session.CurrentNumbers : [],
            SolvedCount = session.SolvedCount,
            MistakeCount = session.MistakeCount,
            ServerTime = now,
            Deadline = session.Deadline,
            IsFinished = session.FinishedAt is not null,
            EndReason = session.EndReason,
            Outcome = outcome,
        };

    // Время берётся после получения блокировки: ожидание другой транзакции не должно «отматывать» часы.
    private async Task<T?> InUserLockAsync<T>(string userId, Func<ApplicationUser, DateTimeOffset, Task<T?>> action)
        where T : class
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var user = await LockUserAsync(userId)
            ?? throw new InvalidOperationException("Аккаунт текущего пользователя не найден.");
        var result = await action(user, time.GetUtcNow());
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return result;
    }

    private async Task<GameSession?> LockActiveSessionAsync(string userId) =>
        (await db.GameSessions
            .FromSql($"""SELECT * FROM "GameSessions" WHERE "UserId" = {userId} AND "FinishedAt" IS NULL FOR UPDATE""")
            .ToListAsync())
        .SingleOrDefault();

    private async Task<GameSession?> LockSessionAsync(string userId, Guid sessionId) =>
        (await db.GameSessions
            .FromSql($"""SELECT * FROM "GameSessions" WHERE "Id" = {sessionId} AND "UserId" = {userId} FOR UPDATE""")
            .ToListAsync())
        .SingleOrDefault();
}
