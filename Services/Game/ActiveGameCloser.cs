using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;

namespace ascending_dispersion_game.Services.Game;

public interface IActiveGameCloser
{
    /// <summary>
    /// Завершает активную игру пользователя по решению администратора. Вызывать в транзакции вызывающего
    /// после <see cref="GameSessionStore.LockUserAsync"/>: так соблюдается порядок блокировок «пользователь → сессия».
    /// Истёкшая игра заканчивается с <see cref="GameEndReason.TimeExpired"/> в момент дедлайна.
    /// </summary>
    Task EndActiveAsync(string userId, GameEndReason reason);
}

public class ActiveGameCloser(ApplicationDbContext db, GameSessionStore store, TimeProvider time) : IActiveGameCloser
{
    public async Task EndActiveAsync(string userId, GameEndReason reason)
    {
        if (await store.LockActiveSessionAsync(userId) is not { } session)
        {
            return;
        }

        var now = time.GetUtcNow();
        var expired = now >= session.Deadline;
        session.FinishedAt = expired ? session.Deadline : now;
        session.EndReason = expired ? GameEndReason.TimeExpired : reason;
        await db.SaveChangesAsync();
    }
}
