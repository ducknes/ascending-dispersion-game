using System.ComponentModel.DataAnnotations;
using ascending_dispersion_game.Models;

namespace ascending_dispersion_game.ViewModels.Game;

/// <summary>Поля уровня «Свой». Списки времени, штрафа и бонуса проверяет <see cref="GameSettingsInputModel"/>.</summary>
public class CustomSettingsInputModel
{
    [Range(GameSettings.MinNumberCount, GameSettings.MaxNumberCount, ErrorMessage = "Количество чисел — от {1} до {2}.")]
    [Display(Name = "Количество чисел")]
    public int NumberCount { get; set; } = GameSettings.Default.NumberCount;

    [Range(GameSettings.MinRangeValue, GameSettings.MaxRangeValue, ErrorMessage = "Минимум — от {1} до {2}.")]
    [Display(Name = "Минимум")]
    public int MinNumber { get; set; } = GameSettings.Default.MinNumber;

    [Range(GameSettings.MinRangeValue, GameSettings.MaxRangeValue, ErrorMessage = "Максимум — от {1} до {2}.")]
    [Display(Name = "Максимум")]
    public int MaxNumber { get; set; } = GameSettings.Default.MaxNumber;

    [Display(Name = "Время, секунд")]
    public int DurationSeconds { get; set; } = GameSettings.Default.DurationSeconds;

    [Display(Name = "Штраф за ошибку, секунд")]
    public int PenaltySeconds { get; set; } = GameSettings.Default.PenaltySeconds;

    [Display(Name = "Бонус за верный набор, секунд")]
    public int BonusSeconds { get; set; } = GameSettings.Default.BonusSeconds;

    [Display(Name = "Близкие числа")]
    public bool CloseNumbers { get; set; }
}
