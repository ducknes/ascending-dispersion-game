namespace ascending_dispersion_game.Services.Administration;

/// <summary>Аккаунт в административном списке и на страницах действий.</summary>
public record UserSummary
{
    public required string Id { get; init; }

    public required string Nickname { get; init; }

    public required string Email { get; init; }

    public required string Role { get; init; }

    public DateTimeOffset? LockedOutUntil { get; init; }

    public required bool IsBanned { get; init; }

    public DateTimeOffset? BannedUntil { get; init; }

    public string? BanReason { get; init; }

    public required bool IsDeleted { get; init; }
}

public record AdminUserUpdate(string Nickname, string Email, bool EmailConfirmed);

/// <summary>Локальное время из datetime-local; пустое значение — бессрочный бан.</summary>
public record BanCommand(DateTime? Until, string Reason);

public record PasswordReset(string NewPassword);
