namespace ascending_dispersion_game.ViewModels.AdminUsers;

/// <summary>Обычный пользователь в админке: строка списка и заголовок страниц действий.</summary>
public class UserListItemViewModel
{
    public required string Id { get; init; }

    public required string Nickname { get; init; }

    public required string Email { get; init; }

    /// <summary>Бан действует сейчас; истёкший срочный бан сюда не попадает.</summary>
    public required bool IsBanned { get; init; }

    /// <summary><c>null</c> при действующем бане — бессрочный.</summary>
    public DateTimeOffset? BannedUntil { get; init; }

    public string? BanReason { get; init; }

    public required bool IsDeleted { get; init; }
}
