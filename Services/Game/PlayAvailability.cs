namespace ascending_dispersion_game.Services.Game;

/// <summary>Можно ли начать игру. При бане — его срок (<c>null</c> — бессрочный) и причина.</summary>
public record PlayAvailability(bool CanPlay, DateTimeOffset? BannedUntil, string? BanReason);
