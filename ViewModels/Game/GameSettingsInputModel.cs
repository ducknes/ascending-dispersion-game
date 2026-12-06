using System.ComponentModel.DataAnnotations;
using ascending_dispersion_game.Models;

namespace ascending_dispersion_game.ViewModels.Game;

/// <summary>
/// Форма настроек перед стартом. Поля «Своего» уровня вложены в <see cref="Custom"/>: пока выбран готовый уровень,
/// они отключены в форме, браузер их не отправляет, и ошибок по скрытым полям нет.
/// </summary>
public class GameSettingsInputModel : IValidatableObject
{
    [Display(Name = "Уровень")]
    public DifficultyLevel Level { get; set; } = DifficultyLevel.Easy;

    public CustomSettingsInputModel? Custom { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(Level))
        {
            yield return new ValidationResult("Неизвестный уровень.", [nameof(Level)]);
            yield break;
        }

        if (Level != DifficultyLevel.Custom)
        {
            yield break;
        }

        if (Custom is not { } c)
        {
            yield return new ValidationResult("Задайте параметры своего уровня.", [nameof(Custom)]);
            yield break;
        }

        if (!GameSettings.AllowedDurations.Contains(c.DurationSeconds))
        {
            yield return Field("Недопустимое время игры.", nameof(c.DurationSeconds));
        }

        if (!GameSettings.AllowedPenalties.Contains(c.PenaltySeconds))
        {
            yield return Field("Недопустимый штраф.", nameof(c.PenaltySeconds));
        }

        if (!GameSettings.AllowedBonuses.Contains(c.BonusSeconds))
        {
            yield return Field("Недопустимый бонус.", nameof(c.BonusSeconds));
        }

        if (c.MinNumber >= c.MaxNumber)
        {
            yield return Field("Максимум должен быть больше минимума.", nameof(c.MaxNumber));
        }
        else if ((long)c.MaxNumber - c.MinNumber + 1 < c.NumberCount)
        {
            yield return Field("В диапазоне не хватает уникальных чисел для такого количества.", nameof(c.NumberCount));
        }
    }

    /// <summary>Вызывать после успешной валидации модели.</summary>
    public GameSettings ToSettings() => Level == DifficultyLevel.Custom
        ? GameSettings.Custom(
            Custom!.NumberCount, Custom.MinNumber, Custom.MaxNumber,
            Custom.DurationSeconds, Custom.PenaltySeconds, Custom.BonusSeconds, Custom.CloseNumbers)
        : GameSettings.ForLevel(Level);

    private static ValidationResult Field(string message, string property) =>
        new(message, [$"{nameof(Custom)}.{property}"]);
}
