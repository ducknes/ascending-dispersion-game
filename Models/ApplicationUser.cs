using Microsoft.AspNetCore.Identity;

namespace ascending_dispersion_game.Models;

/// <summary>
/// Аккаунт сайта. Публичный ник хранится в <see cref="IdentityUser.UserName"/>,
/// поэтому его уникальность обеспечивают Identity и индекс по нормализованному имени.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public const int BanReasonMaxLength = 500;

    /// <summary>Игровой бан; хранится отдельно от защитного Identity lockout.</summary>
    public bool IsBanned { get; set; }

    /// <summary>Момент окончания бана; <c>null</c> при <see cref="IsBanned"/> означает бессрочный бан.</summary>
    public DateTimeOffset? BannedUntil { get; set; }

    public string? BanReason { get; set; }

    /// <summary>Действует ли бан в момент <paramref name="now"/>: срочный бан истекает сам.</summary>
    public bool IsBanActive(DateTimeOffset now) => IsBanned && (BannedUntil is null || BannedUntil > now);

    /// <summary>Мягкое удаление: аккаунт скрыт, но данные, ник и email остаются занятыми.</summary>
    public DateTimeOffset? DeletedAt { get; set; }
}
