namespace ascending_dispersion_game.Services.Accounts;

public record RegisterCommand(string Nickname, string Email, string Password);

public record LoginCommand(string Email, string Password, bool RememberMe);

public record ProfileData(string Nickname, string Email);

public record AccountDetails(
    string Nickname,
    string Email,
    bool IsAdmin,
    bool IsBanned,
    DateTimeOffset? BannedUntil,
    string? BanReason);

public record PasswordChange(string CurrentPassword, string NewPassword);
