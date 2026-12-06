using ascending_dispersion_game.Services.Accounts;

namespace ascending_dispersion_game.ViewModels.Account;

/// <summary>Данные кабинета для отображения.</summary>
public class AccountDetailsViewModel
{
    public required string Nickname { get; init; }

    public required string Email { get; init; }

    public required bool IsAdmin { get; init; }

    public required bool IsBanned { get; init; }

    /// <summary><c>null</c> при действующем бане — бессрочный.</summary>
    public DateTimeOffset? BannedUntil { get; init; }

    public string? BanReason { get; init; }

    public static AccountDetailsViewModel From(AccountDetails details) =>
        new()
        {
            Nickname = details.Nickname,
            Email = details.Email,
            IsAdmin = details.IsAdmin,
            IsBanned = details.IsBanned,
            BannedUntil = details.BannedUntil,
            BanReason = details.BanReason,
        };
}
