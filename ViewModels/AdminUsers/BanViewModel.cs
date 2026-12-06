using System.ComponentModel.DataAnnotations;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.Administration;

namespace ascending_dispersion_game.ViewModels.AdminUsers;

public class BanViewModel
{
    /// <summary>Локальное время сервера из поля datetime-local; пусто — бессрочный бан.</summary>
    [DataType(DataType.DateTime)]
    [Display(Name = "Бан до (пусто — бессрочно)")]
    public DateTime? Until { get; set; }

    [Required(ErrorMessage = "Укажите причину.")]
    [StringLength(ApplicationUser.BanReasonMaxLength)]
    [Display(Name = "Причина")]
    public string Reason { get; set; } = "";

    public static BanViewModel From(UserSummary user) =>
        new() { Until = user.BannedUntil?.LocalDateTime, Reason = user.BanReason ?? "" };

    public BanCommand ToCommand() => new(Until, Reason);
}
