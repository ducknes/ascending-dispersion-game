using System.Security.Claims;
using ascending_dispersion_game.Models;
using Microsoft.AspNetCore.Identity;

namespace ascending_dispersion_game.Services.Accounts;

public interface IAccountService
{
    Task<IdentityResult> RegisterAsync(RegisterCommand command);

    Task<bool> LoginAsync(LoginCommand command);

    Task LogoutAsync();

    Task<AccountDetails> GetDetailsAsync(ClaimsPrincipal principal);

    Task<ProfileData> GetProfileAsync(ClaimsPrincipal principal);

    Task<IdentityResult> UpdateProfileAsync(ClaimsPrincipal principal, ProfileData profile);

    Task<IdentityResult> ChangePasswordAsync(ClaimsPrincipal principal, PasswordChange change);
}

/// <summary>Регистрация, вход и самостоятельное управление своим аккаунтом.</summary>
public class AccountService(
    IUserCreator creator,
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    TimeProvider time) : IAccountService
{
    /// <summary>Создаёт аккаунт только с ролью <see cref="Roles.User"/> и сразу выполняет вход.</summary>
    public async Task<IdentityResult> RegisterAsync(RegisterCommand command)
    {
        var (result, user) = await creator.CreateRegularAsync(command.Nickname, command.Email, command.Password);
        if (!result.Succeeded)
        {
            return result;
        }

        await signIn.SignInAsync(user, isPersistent: false);
        return result;
    }

    /// <summary>
    /// Вход по email. Неизвестный email, неверный пароль и защитный lockout неразличимы для вызывающего,
    /// чтобы не раскрывать существование аккаунта. Lockout не связан с игровым баном.
    /// </summary>
    public async Task<bool> LoginAsync(LoginCommand command)
    {
        var user = await users.FindByEmailAsync(command.Email.Trim());
        // Скрытый аккаунт неотличим от несуществующего.
        if (user is null || user.DeletedAt is not null)
        {
            return false;
        }

        var result = await signIn.PasswordSignInAsync(user, command.Password, command.RememberMe, lockoutOnFailure: true);
        return result.Succeeded;
    }

    public Task LogoutAsync() => signIn.SignOutAsync();

    public async Task<AccountDetails> GetDetailsAsync(ClaimsPrincipal principal)
    {
        var user = await RequireUserAsync(principal);
        var banned = user.IsBanActive(time.GetUtcNow());
        return new AccountDetails(
            user.UserName!,
            user.Email!,
            await users.IsInRoleAsync(user, Roles.Admin),
            banned,
            banned ? user.BannedUntil : null,
            banned ? user.BanReason : null);
    }

    public async Task<ProfileData> GetProfileAsync(ClaimsPrincipal principal)
    {
        var user = await RequireUserAsync(principal);
        return new ProfileData(user.UserName!, user.Email!);
    }

    public async Task<IdentityResult> UpdateProfileAsync(ClaimsPrincipal principal, ProfileData profile)
    {
        var user = await RequireUserAsync(principal);
        // Одно сохранение: ник и email меняются вместе или не меняются вовсе.
        user.UserName = profile.Nickname.Trim();
        user.Email = profile.Email.Trim();
        var result = await users.UpdateAsync(user);
        if (result.Succeeded)
        {
            // Обновляем cookie, чтобы в шапке сразу отображался новый ник.
            await signIn.RefreshSignInAsync(user);
        }

        return result;
    }

    public async Task<IdentityResult> ChangePasswordAsync(ClaimsPrincipal principal, PasswordChange change)
    {
        var user = await RequireUserAsync(principal);
        var result = await users.ChangePasswordAsync(user, change.CurrentPassword, change.NewPassword);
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
