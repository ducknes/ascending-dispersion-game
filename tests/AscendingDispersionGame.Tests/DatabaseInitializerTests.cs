using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AscendingDispersionGame.Tests;

[Collection(PostgresCollection.Name)]
public class DatabaseInitializerTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Startup_OnEmptyDatabase_AppliesMigrationsAndCreatesRolesAndAdmin()
    {
        await using var app = postgres.CreateApp();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.True(await roles.RoleExistsAsync(Roles.Admin));
        Assert.True(await roles.RoleExistsAsync(Roles.User));
        var admin = Assert.Single(await users.GetUsersInRoleAsync(Roles.Admin));
        Assert.Equal(PostgresFixture.AdminNickname, admin.UserName);
        Assert.Equal(PostgresFixture.AdminEmail, admin.Email);
        Assert.True(await users.CheckPasswordAsync(admin, PostgresFixture.AdminPassword));
    }

    [Fact]
    public async Task Restart_DoesNotDuplicateRolesOrResetAdminPassword()
    {
        var database = postgres.NewDatabase();
        await using (var first = postgres.CreateApp(database))
        {
            _ = first.Services;
        }

        await using var second = postgres.CreateApp(database, adminPassword: "Changed-Pass2");
        await using var scope = second.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        Assert.Equal(2, await db.Roles.CountAsync());
        var admin = Assert.Single(await db.Users.ToListAsync());
        Assert.True(await users.CheckPasswordAsync(admin, PostgresFixture.AdminPassword));
    }

    [Fact]
    public async Task Startup_WithoutAdminSettingsOnEmptyDatabase_FailsWithClearMessage()
    {
        await using var app = PostgresFixture.CreateApp(postgres.NewDatabase(), "", "", "");

        var error = Assert.Throws<InvalidOperationException>(() => app.Services);

        Assert.Contains("Admin:Password", error.Message);
    }

    [Theory]
    [InlineData("HIDDEN", "other@example.test")]
    [InlineData("other", "Hidden@Example.Test")]
    public async Task Database_RejectsNormalizedNicknameOrEmailOfHiddenAccount(string nickname, string email)
    {
        await using var app = postgres.CreateApp();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var hidden = new ApplicationUser { UserName = "hidden", Email = "hidden@example.test" };
        Assert.True((await users.CreateAsync(hidden, "User-Pass1")).Succeeded);
        hidden.DeletedAt = DateTimeOffset.UtcNow;
        Assert.True((await users.UpdateAsync(hidden)).Succeeded);

        // В обход валидаторов Identity: уникальность должна держать сама БД.
        db.Users.Add(new ApplicationUser
        {
            UserName = nickname,
            NormalizedUserName = users.NormalizeName(nickname),
            Email = email,
            NormalizedEmail = users.NormalizeEmail(email),
        });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        var postgresError = Assert.IsType<PostgresException>(error.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgresError.SqlState);
    }
}
