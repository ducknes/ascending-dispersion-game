using ascending_dispersion_game.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ascending_dispersion_game.Data;

/// <summary>Применяет миграции, создаёт роли и первого администратора. Безопасен при повторном запуске.</summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;

        await provider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { Roles.Admin, Roles.User })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole(role)), $"создать роль {role}");
            }
        }

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        // Администратор создаётся только один раз: повторный запуск не трогает его пароль и данные.
        if ((await userManager.GetUsersInRoleAsync(Roles.Admin)).Count > 0)
        {
            return;
        }

        var config = provider.GetRequiredService<IConfiguration>();
        var email = config["Admin:Email"];
        var nickname = config["Admin:Nickname"];
        var password = config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(nickname) || string.IsNullOrEmpty(password))
        {
            throw new InvalidOperationException(
                "Администратор ещё не создан: задайте Admin:Email, Admin:Nickname и Admin:Password " +
                "через user-secrets или переменные окружения Admin__Email, Admin__Nickname, Admin__Password.");
        }

        var admin = new ApplicationUser { UserName = nickname, Email = email };
        EnsureSucceeded(await userManager.CreateAsync(admin, password), "создать администратора");
        EnsureSucceeded(await userManager.AddToRoleAsync(admin, Roles.Admin), "назначить роль администратора");
    }

    private static void EnsureSucceeded(IdentityResult result, string action)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Не удалось {action}: {errors}");
        }
    }
}
