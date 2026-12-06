using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.Accounts;
using ascending_dispersion_game.Services.Common;
using ascending_dispersion_game.Services.Game;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ascending_dispersion_game.Services.Administration;

public interface IUserAdministrationService
{
    Task<PagedList<UserSummary>> ListAsync(string? search, int page);

    Task<UserSummary?> GetAsync(string id);

    Task<IdentityResult> CreateAsync(RegisterCommand command);

    Task<AdminUserUpdate?> GetProfileAsync(string id);

    Task<IdentityResult?> UpdateProfileAsync(string id, AdminUserUpdate input);

    Task<IdentityResult?> ResetPasswordAsync(string id, PasswordReset input);

    Task<IdentityResult?> BanAsync(string id, BanCommand input);

    Task<IdentityResult?> UnbanAsync(string id);

    Task<IdentityResult?> DeleteAsync(string id);

    Task<IdentityResult?> UnlockAsync(string id);

    Task<IdentityResult?> RestoreAsync(string id);

    Task<IdentityResult?> ChangeRoleAsync(string actorId, string targetId, string newRole);
}

/// <summary>
/// Управление пользователями администратором. Аккаунты с ролью <see cref="Roles.Admin"/> есть только в списке
/// и для смены роли; для остальных операций методы возвращают <c>null</c>, как для неизвестного id.
/// </summary>
public class UserAdministrationService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    IUserCreator creator,
    ILookupNormalizer normalizer,
    GameSessionStore store,
    IActiveGameCloser games,
    TimeProvider time) : IUserAdministrationService
{
    public const int PageSize = 20;

    /// <summary>Все аккаунты, включая администраторов и скрытых; поиск по части ника или email.</summary>
    public Task<PagedList<UserSummary>> ListAsync(string? search, int page)
    {
        var found = db.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var name = normalizer.NormalizeName(search.Trim());
            var email = normalizer.NormalizeEmail(search.Trim());
            found = found.Where(u => u.NormalizedUserName!.Contains(name) || u.NormalizedEmail!.Contains(email));
        }

        return Items(found, time.GetUtcNow()).ToPageAsync(page, PageSize);
    }

    public Task<UserSummary?> GetAsync(string id) =>
        Items(db.Users.Where(u => u.Id == id), time.GetUtcNow())
            .Where(i => i.Role == Roles.User)
            .SingleOrDefaultAsync();

    /// <summary>Создаёт аккаунт только с ролью <see cref="Roles.User"/>.</summary>
    public async Task<IdentityResult> CreateAsync(RegisterCommand command) =>
        (await creator.CreateRegularAsync(command.Nickname, command.Email, command.Password)).Result;

    public async Task<AdminUserUpdate?> GetProfileAsync(string id) =>
        await FindManagedAsync(id) is { } user
            ? new AdminUserUpdate(user.UserName!, user.Email!, user.EmailConfirmed)
            : null;

    public Task<IdentityResult?> UpdateProfileAsync(string id, AdminUserUpdate input) =>
        ModifyAsync(id, user =>
        {
            user.UserName = input.Nickname.Trim();
            user.Email = input.Email.Trim();
            user.EmailConfirmed = input.EmailConfirmed;
            return users.UpdateAsync(user);
        });

    /// <summary>Новый пароль без знания старого; смена security stamp завершает сессии пользователя.</summary>
    public Task<IdentityResult?> ResetPasswordAsync(string id, PasswordReset input) =>
        ModifyAsync(id, async user =>
            await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), input.NewPassword));

    public Task<IdentityResult?> BanAsync(string id, BanCommand input)
    {
        DateTimeOffset? until = input.Until is { } local
            ? new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Local)).ToUniversalTime()
            : null;
        if (until <= time.GetUtcNow())
        {
            return Task.FromResult<IdentityResult?>(
                IdentityResult.Failed(new IdentityError { Description = "Дата окончания бана должна быть в будущем." }));
        }

        return ModifyAndEndGameAsync(id, GameEndReason.Banned, user =>
        {
            user.IsBanned = true;
            user.BannedUntil = until;
            user.BanReason = input.Reason.Trim();
            return users.UpdateAsync(user);
        });
    }

    public Task<IdentityResult?> UnbanAsync(string id) =>
        ModifyAsync(id, user =>
        {
            user.IsBanned = false;
            user.BannedUntil = null;
            user.BanReason = null;
            return users.UpdateAsync(user);
        });

    /// <summary>
    /// Мягкое удаление. Новый security stamp делает недействительными уже выданные cookie:
    /// они проверяются на каждом запросе (см. <c>SecurityStampValidatorOptions</c> в Program).
    /// </summary>
    public Task<IdentityResult?> DeleteAsync(string id) =>
        ModifyAndEndGameAsync(id, GameEndReason.Deleted, user =>
        {
            user.DeletedAt ??= time.GetUtcNow();
            return users.UpdateSecurityStampAsync(user);
        });

    /// <summary>Снимает защитную блокировку входа после неверных паролей; сама защита (<c>LockoutEnabled</c>) остаётся.</summary>
    public Task<IdentityResult?> UnlockAsync(string id) =>
        ModifyAsync(id, user =>
        {
            user.LockoutEnd = null;
            user.AccessFailedCount = 0;
            return users.UpdateAsync(user);
        });

    /// <summary>Возвращает тот же аккаунт; бан не снимается.</summary>
    public Task<IdentityResult?> RestoreAsync(string id) =>
        ModifyAsync(id, user =>
        {
            user.DeletedAt = null;
            return users.UpdateAsync(user);
        });

    /// <summary>
    /// Смена роли любого аккаунта, кроме своего: так в системе всегда остаётся действующий администратор.
    /// Повышение снимает бан и завершает активную игру: администратор не играет и не банится.
    /// Новые роли попадают в cookie следующим же запросом (см. <c>SecurityStampValidatorOptions</c> в Program).
    /// </summary>
    public async Task<IdentityResult?> ChangeRoleAsync(string actorId, string targetId, string newRole)
    {
        var oldRole = newRole == Roles.Admin ? Roles.User : Roles.Admin;
        await using var transaction = await db.Database.BeginTransactionAsync();
        await store.LockUserAsync(targetId);
        if (actorId == targetId || await users.FindByIdAsync(targetId) is not { } user)
        {
            return null;
        }

        if (user.DeletedAt is not null)
        {
            return IdentityResult.Failed(new IdentityError { Description = "Сначала восстановите аккаунт." });
        }

        // Повторная отправка формы: роль уже та, что нужна.
        if (!await users.IsInRoleAsync(user, oldRole))
        {
            return IdentityResult.Success;
        }

        if (newRole == Roles.Admin)
        {
            user.IsBanned = false;
            user.BannedUntil = null;
            user.BanReason = null;
        }

        var result = await users.RemoveFromRoleAsync(user, oldRole);
        if (result.Succeeded)
        {
            result = await users.AddToRoleAsync(user, newRole);
        }

        if (!result.Succeeded)
        {
            return result;
        }

        if (newRole == Roles.Admin)
        {
            await games.EndActiveAsync(user.Id, GameEndReason.RoleChanged);
        }

        await transaction.CommitAsync();
        return result;
    }

    // У каждого аккаунта ровно одна роль: её назначают регистрация, создание админом, инициализация и смена роли.
    private IQueryable<UserSummary> Items(IQueryable<ApplicationUser> source, DateTimeOffset now) =>
        from u in source
        join ur in db.UserRoles on u.Id equals ur.UserId
        join r in db.Roles on ur.RoleId equals r.Id
        let banned = u.IsBanned && (u.BannedUntil == null || u.BannedUntil > now)
        orderby u.NormalizedUserName
        select new UserSummary
        {
            Id = u.Id,
            Nickname = u.UserName!,
            Email = u.Email!,
            Role = r.Name!,
            LockedOutUntil = u.LockoutEnd > now ? u.LockoutEnd : null,
            IsBanned = banned,
            BannedUntil = banned ? u.BannedUntil : null,
            BanReason = banned ? u.BanReason : null,
            IsDeleted = u.DeletedAt != null,
        };

    private async Task<ApplicationUser?> FindManagedAsync(string id) =>
        await users.FindByIdAsync(id) is { } user && !await users.IsInRoleAsync(user, Roles.Admin) ? user : null;

    private async Task<IdentityResult?> ModifyAsync(string id, Func<ApplicationUser, Task<IdentityResult>> change) =>
        await FindManagedAsync(id) is { } user ? await change(user) : null;

    /// <summary>
    /// Изменение, после которого играть нельзя: активная игра завершается в той же транзакции.
    /// Порядок блокировок «пользователь → сессия» общий с <see cref="GameService"/>.
    /// </summary>
    private async Task<IdentityResult?> ModifyAndEndGameAsync(
        string id, GameEndReason reason, Func<ApplicationUser, Task<IdentityResult>> change)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await store.LockUserAsync(id);
        if (await FindManagedAsync(id) is not { } user)
        {
            return null;
        }

        var result = await change(user);
        if (!result.Succeeded)
        {
            return result;
        }

        await games.EndActiveAsync(user.Id, reason);
        await transaction.CommitAsync();
        return result;
    }
}
