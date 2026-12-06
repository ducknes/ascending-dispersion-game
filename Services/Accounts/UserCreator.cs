using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
using Microsoft.AspNetCore.Identity;

namespace ascending_dispersion_game.Services.Accounts;

public interface IUserCreator
{
    /// <summary>Создаёт пользователя и назначает роль User в одной транзакции.</summary>
    Task<(IdentityResult Result, ApplicationUser User)> CreateRegularAsync(string nickname, string email, string password);
}

public class UserCreator(ApplicationDbContext db, UserManager<ApplicationUser> users) : IUserCreator
{
    public async Task<(IdentityResult Result, ApplicationUser User)> CreateRegularAsync(
        string nickname, string email, string password)
    {
        var user = new ApplicationUser { UserName = nickname.Trim(), Email = email.Trim() };

        // Аккаунт без роли не должен остаться в БД, если назначение роли не удалось.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            return (result, user);
        }

        result = await users.AddToRoleAsync(user, Roles.User);
        if (!result.Succeeded)
        {
            return (result, user);
        }

        await transaction.CommitAsync();
        return (result, user);
    }
}
