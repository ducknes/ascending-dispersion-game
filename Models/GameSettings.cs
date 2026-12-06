namespace ascending_dispersion_game.Models;

/// <summary>Настройки игры; неизменны в течение игры. Недопустимые значения отклоняются конструктором.</summary>
public sealed record GameSettings
{
    public const int MinNumberCount = 3;
    public const int MaxNumberCount = 10;
    public const int MinMaxNumber = 10;
    public const int MaxMaxNumber = 999;

    public static readonly IReadOnlyList<int> AllowedDurations = [30, 60, 120];

    public static GameSettings Default { get; } = new(5, 25, 60);

    // MinMaxNumber >= MaxNumberCount, поэтому уникальных чисел в диапазоне всегда хватает.
    public GameSettings(int numberCount, int maxNumber, int durationSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(numberCount, MinNumberCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(numberCount, MaxNumberCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxNumber, MinMaxNumber);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxNumber, MaxMaxNumber);
        if (!AllowedDurations.Contains(durationSeconds))
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds), durationSeconds, "Недопустимое время игры.");
        }

        NumberCount = numberCount;
        MaxNumber = maxNumber;
        DurationSeconds = durationSeconds;
    }

    public int NumberCount { get; }

    /// <summary>Числа берутся из диапазона 1..MaxNumber.</summary>
    public int MaxNumber { get; }

    public int DurationSeconds { get; }
}
