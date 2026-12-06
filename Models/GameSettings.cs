namespace ascending_dispersion_game.Models;

/// <summary>
/// Настройки игры; неизменны в течение игры. Создаются только через <see cref="ForLevel"/> и <see cref="Custom"/>,
/// чтобы уровень и параметры не расходились. Недопустимые значения отклоняются.
/// </summary>
public sealed record GameSettings
{
    public const int MinNumberCount = 3;
    public const int MaxNumberCount = 15;
    public const int MinRangeValue = -999;
    public const int MaxRangeValue = 999;

    public static readonly IReadOnlyList<int> AllowedDurations = [15, 30, 45, 60, 90, 120, 180];
    public static readonly IReadOnlyList<int> AllowedPenalties = [0, 2, 5, 7, 10];
    public static readonly IReadOnlyList<int> AllowedBonuses = [0, 1, 2, 3, 5];

    public static GameSettings Default { get; } = ForLevel(DifficultyLevel.Easy);

    private GameSettings(
        DifficultyLevel level, int numberCount, int minNumber, int maxNumber,
        int durationSeconds, int penaltySeconds, int bonusSeconds, bool closeNumbers)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(numberCount, MinNumberCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(numberCount, MaxNumberCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(minNumber, MinRangeValue);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxNumber, MaxRangeValue);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(minNumber, maxNumber);
        if (maxNumber - minNumber + 1 < numberCount)
        {
            throw new ArgumentOutOfRangeException(nameof(numberCount), numberCount, "В диапазоне не хватает уникальных чисел.");
        }

        ThrowIfNotAllowed(durationSeconds, AllowedDurations, nameof(durationSeconds));
        ThrowIfNotAllowed(penaltySeconds, AllowedPenalties, nameof(penaltySeconds));
        ThrowIfNotAllowed(bonusSeconds, AllowedBonuses, nameof(bonusSeconds));

        Level = level;
        NumberCount = numberCount;
        MinNumber = minNumber;
        MaxNumber = maxNumber;
        DurationSeconds = durationSeconds;
        PenaltySeconds = penaltySeconds;
        BonusSeconds = bonusSeconds;
        CloseNumbers = closeNumbers;
    }

    public DifficultyLevel Level { get; }

    public int NumberCount { get; }

    /// <summary>Числа берутся из диапазона MinNumber..MaxNumber включительно.</summary>
    public int MinNumber { get; }

    public int MaxNumber { get; }

    public int DurationSeconds { get; }

    /// <summary>На сколько секунд ошибка приближает конец игры.</summary>
    public int PenaltySeconds { get; }

    /// <summary>На сколько секунд верный набор отдаляет конец игры.</summary>
    public int BonusSeconds { get; }

    /// <summary>Числа набора берутся из узкого окна внутри диапазона.</summary>
    public bool CloseNumbers { get; }

    public static GameSettings ForLevel(DifficultyLevel level) => level switch
    {
        DifficultyLevel.Easy => new(level, 4, 1, 20, 120, 2, 0, false),
        DifficultyLevel.Medium => new(level, 6, 1, 50, 90, 5, 2, false),
        DifficultyLevel.Hard => new(level, 9, -50, 100, 60, 7, 3, false),
        DifficultyLevel.Expert => new(level, 12, -999, 999, 45, 10, 3, true),
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Нет готовых параметров для уровня."),
    };

    public static GameSettings Custom(
        int numberCount, int minNumber, int maxNumber,
        int durationSeconds, int penaltySeconds, int bonusSeconds, bool closeNumbers) =>
        new(DifficultyLevel.Custom, numberCount, minNumber, maxNumber, durationSeconds, penaltySeconds, bonusSeconds, closeNumbers);

    private static void ThrowIfNotAllowed(int value, IReadOnlyList<int> allowed, string paramName)
    {
        if (!allowed.Contains(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Значение не из списка допустимых.");
        }
    }
}
