using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.ViewModels.Account;
using ascending_dispersion_game.ViewModels.AdminUsers;
using ascending_dispersion_game.Services.Game;
using Microsoft.AspNetCore.Identity;

namespace ascending_dispersion_game.Services;

/// <summary>
/// Управление обычными пользователями администратором. Аккаунты с ролью <see cref="Roles.Admin"/>
/// для этих операций не существуют: методы возвращают <c>null</c>, как для неизвестного id.
/// </summary>
public class UserAdministrationService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    GameSessionStore store,
    IActiveGameCloser games,
    TimeProvider time)
{
    /// <summary>Все обычные пользователи, включая скрытых.</summary>
    public async Task<IReadOnlyList<UserListItemViewModel>> ListAsync()
    {
        // shortcut: список целиком в памяти без страниц, перейти на постраничный запрос при сотнях аккаунтов.
        var now = time.GetUtcNow();
        return (await users.GetUsersInRoleAsync(Roles.User))
            .OrderBy(u => u.NormalizedUserName, StringComparer.Ordinal)
            .Select(u => ToItem(u, now))
            .ToList();
    }

    public async Task<UserListItemViewModel?> GetAsync(string id) =>
        await FindManagedAsync(id) is { } user ? ToItem(user, time.GetUtcNow()) : null;

    /// <summary>Создаёт аккаунт только с ролью <see cref="Roles.User"/>.</summary>
    public async Task<IdentityResult> CreateAsync(RegisterViewModel input)
    {
        var user = new ApplicationUser { UserName = input.Nickname.Trim(), Email = input.Email.Trim() };

        // Аккаунт без роли не должен остаться в БД, если назначение роли не удалось.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var result = await users.CreateAsync(user, input.Password);
        if (!result.Succeeded)
        {
            return result;
        }

        result = await users.AddToRoleAsync(user, Roles.User);
        if (!result.Succeeded)
        {
            return result;
        }

        await transaction.CommitAsync();
        return IdentityResult.Success;
    }

    public async Task<EditProfileViewModel?> GetProfileAsync(string id) =>
        await FindManagedAsync(id) is { } user
            ? new EditProfileViewModel { Nickname = user.UserName!, Email = user.Email! }
            : null;

    public Task<IdentityResult?> UpdateProfileAsync(string id, EditProfileViewModel input) =>
        ModifyAsync(id, user =>
        {
            user.UserName = input.Nickname.Trim();
            user.Email = input.Email.Trim();
            return users.UpdateAsync(user);
        });

    /// <summary>Новый пароль без знания старого; смена security stamp завершает сессии пользователя.</summary>
    public Task<IdentityResult?> ResetPasswordAsync(string id, ResetPasswordViewModel input) =>
        ModifyAsync(id, async user =>
            await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), input.NewPassword));

    public Task<IdentityResult?> BanAsync(string id, BanViewModel input)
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

    /// <summary>Возвращает тот же аккаунт; бан не снимается.</summary>
    public Task<IdentityResult?> RestoreAsync(string id) =>
        ModifyAsync(id, user =>
        {
            user.DeletedAt = null;
            return users.UpdateAsync(user);
        });

    private static UserListItemViewModel ToItem(ApplicationUser user, DateTimeOffset now)
    {
        var banned = user.IsBanActive(now);
        return new UserListItemViewModel
        {
            Id = user.Id,
            Nickname = user.UserName!,
            Email = user.Email!,
            IsBanned = banned,
            BannedUntil = banned ? user.BannedUntil : null,
            BanReason = banned ? user.BanReason : null,
            IsDeleted = user.DeletedAt is not null,
        };
    }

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
