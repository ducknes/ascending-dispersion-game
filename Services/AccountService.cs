using System.Security.Claims;
using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.ViewModels.Account;
using Microsoft.AspNetCore.Identity;

namespace ascending_dispersion_game.Services;

/// <summary>Регистрация, вход и самостоятельное управление своим аккаунтом.</summary>
public class AccountService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    TimeProvider time)
{
    /// <summary>Создаёт аккаунт только с ролью <see cref="Roles.User"/> и сразу выполняет вход.</summary>
    public async Task<IdentityResult> RegisterAsync(RegisterViewModel input)
    {
        var user = new ApplicationUser { UserName = input.Nickname.Trim(), Email = input.Email.Trim() };

        // Аккаунт без роли не должен остаться в БД, если назначение роли не удалось.
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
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
        }

        await signIn.SignInAsync(user, isPersistent: false);
        return IdentityResult.Success;
    }

    /// <summary>
    /// Вход по email. Неизвестный email, неверный пароль и защитный lockout неразличимы для вызывающего,
    /// чтобы не раскрывать существование аккаунта. Lockout не связан с игровым баном.
    /// </summary>
    public async Task<bool> LoginAsync(LoginViewModel input)
    {
        var user = await users.FindByEmailAsync(input.Email.Trim());
        // Скрытый аккаунт неотличим от несуществующего.
        if (user is null || user.DeletedAt is not null)
        {
            return false;
        }

        var result = await signIn.PasswordSignInAsync(user, input.Password, input.RememberMe, lockoutOnFailure: true);
        return result.Succeeded;
    }

    public Task LogoutAsync() => signIn.SignOutAsync();

    public async Task<AccountDetailsViewModel> GetDetailsAsync(ClaimsPrincipal principal)
    {
        var user = await RequireUserAsync(principal);
        var banned = user.IsBanActive(time.GetUtcNow());
        return new AccountDetailsViewModel
        {
            Nickname = user.UserName!,
            Email = user.Email!,
            IsAdmin = await users.IsInRoleAsync(user, Roles.Admin),
            IsBanned = banned,
            BannedUntil = banned ? user.BannedUntil : null,
            BanReason = banned ? user.BanReason : null,
        };
    }

    public async Task<EditProfileViewModel> GetProfileAsync(ClaimsPrincipal principal)
    {
        var user = await RequireUserAsync(principal);
        return new EditProfileViewModel { Nickname = user.UserName!, Email = user.Email! };
    }

    public async Task<IdentityResult> UpdateProfileAsync(ClaimsPrincipal principal, EditProfileViewModel input)
    {
        var user = await RequireUserAsync(principal);
        // Одно сохранение: ник и email меняются вместе или не меняются вовсе.
        user.UserName = input.Nickname.Trim();
        user.Email = input.Email.Trim();
        var result = await users.UpdateAsync(user);
        if (result.Succeeded)
        {
            // Обновляем cookie, чтобы в шапке сразу отображался новый ник.
            await signIn.RefreshSignInAsync(user);
        }

        return result;
    }

    public async Task<IdentityResult> ChangePasswordAsync(ClaimsPrincipal principal, ChangePasswordViewModel input)
    {
        var user = await RequireUserAsync(principal);
        var result = await users.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
        if (result.Succeeded)
        {
            // Смена пароля меняет security stamp; без обновления текущая cookie позже станет недействительной.
            await signIn.RefreshSignInAsync(user);
        }

        return result;
    }

    // Аккаунты физически не удаляются, поэтому отсутствие пользователя у вошедшего — ошибка, а не сценарий.
    private async Task<ApplicationUser> RequireUserAsync(ClaimsPrincipal principal) =>
        await users.GetUserAsync(principal)
        ?? throw new InvalidOperationException("Аккаунт текущего пользователя не найден.");
}
