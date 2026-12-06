using System.ComponentModel.DataAnnotations;
using ascending_dispersion_game.Models;

namespace ascending_dispersion_game.ViewModels.Game;

/// <summary>Форма настроек перед стартом; значения по умолчанию — <see cref="GameSettings.Default"/>.</summary>
public class GameSettingsInputModel
{
    [Range(GameSettings.MinNumberCount, GameSettings.MaxNumberCount, ErrorMessage = "Количество чисел — от {1} до {2}.")]
    [Display(Name = "Количество чисел")]
    public int NumberCount { get; set; } = GameSettings.Default.NumberCount;

    [Range(GameSettings.MinMaxNumber, GameSettings.MaxMaxNumber, ErrorMessage = "Максимальное число — от {1} до {2}.")]
    [Display(Name = "Максимальное число")]
    public int MaxNumber { get; set; } = GameSettings.Default.MaxNumber;

    // Список должен совпадать с GameSettings.AllowedDurations: атрибуту нужны константы.
    [AllowedValues(30, 60, 120, ErrorMessage = "Время — 30, 60 или 120 секунд.")]
    [Display(Name = "Время, секунд")]
    public int DurationSeconds { get; set; } = GameSettings.Default.DurationSeconds;

    /// <summary>Вызывать после успешной валидации модели.</summary>
    public GameSettings ToSettings() => new(NumberCount, MaxNumber, DurationSeconds);
}
