using ascending_dispersion_game.Services.Administration;

namespace ascending_dispersion_game.ViewModels.AdminUsers;

/// <summary>Аккаунт в админке: строка списка и заголовок страниц действий.</summary>
public class UserListItemViewModel
{
    public required string Id { get; init; }

    public required string Nickname { get; init; }

    public required string Email { get; init; }

    /// <summary>Имя роли из <see cref="Models.Roles"/>.</summary>
    public required string Role { get; init; }

    /// <summary>Защитная блокировка входа Identity действует сейчас; с игровым баном не связана.</summary>
    public DateTimeOffset? LockedOutUntil { get; init; }

    /// <summary>Бан действует сейчас; истёкший срочный бан сюда не попадает.</summary>
    public required bool IsBanned { get; init; }

    /// <summary><c>null</c> при действующем бане — бессрочный.</summary>
    public DateTimeOffset? BannedUntil { get; init; }

    public string? BanReason { get; init; }

    public required bool IsDeleted { get; init; }

    public static UserListItemViewModel From(UserSummary user) =>
        new()
        {
            Id = user.Id,
            Nickname = user.Nickname,
            Email = user.Email,
            Role = user.Role,
            LockedOutUntil = user.LockedOutUntil,
            IsBanned = user.IsBanned,
            BannedUntil = user.BannedUntil,
            BanReason = user.BanReason,
            IsDeleted = user.IsDeleted,
        };
}
