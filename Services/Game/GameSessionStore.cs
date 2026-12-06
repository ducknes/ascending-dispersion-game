using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
using Microsoft.EntityFrameworkCore;

namespace ascending_dispersion_game.Services.Game;

/// <summary>
/// Блокировки строк <c>FOR UPDATE</c> до конца текущей транзакции. Все, кто меняет игру или игрока
/// (игра, бан, удаление), блокируют в едином порядке «пользователь → сессия», поэтому параллельные
/// вкладки, повторы запросов и бан во время ответа выполняются по очереди без взаимоблокировок.
/// </summary>
public class GameSessionStore(ApplicationDbContext db)
{
    /// <summary>
    /// Блокирует строку пользователя — первый шаг порядка «пользователь → сессия».
    /// Данные читаются из БД заново, мимо уже отслеживаемых сущностей.
    /// </summary>
    public async Task<ApplicationUser?> LockUserAsync(string userId) =>
        (await db.Users
            .FromSql($"""SELECT * FROM "AspNetUsers" WHERE "Id" = {userId} FOR UPDATE""")
            .AsNoTracking()
            .ToListAsync())
        .SingleOrDefault();

    public async Task<GameSession?> LockActiveSessionAsync(string userId) =>
        (await db.GameSessions
            .FromSql($"""SELECT * FROM "GameSessions" WHERE "UserId" = {userId} AND "FinishedAt" IS NULL FOR UPDATE""")
            .ToListAsync())
        .SingleOrDefault();

    public async Task<GameSession?> LockSessionAsync(string userId, Guid sessionId) =>
        (await db.GameSessions
            .FromSql($"""SELECT * FROM "GameSessions" WHERE "Id" = {sessionId} AND "UserId" = {userId} FOR UPDATE""")
            .ToListAsync())
        .SingleOrDefault();
}
