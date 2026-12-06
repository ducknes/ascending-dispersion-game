namespace ascending_dispersion_game.Models;

/// <summary>Сведения об уровнях сложности. Параметры готовых уровней — <see cref="GameSettings.ForLevel"/>.</summary>
public static class DifficultyPresets
{
    /// <summary>Готовые уровни в порядке кнопок выбора и вкладок рейтинга.</summary>
    public static IReadOnlyList<DifficultyLevel> Rated { get; } =
        [DifficultyLevel.Easy, DifficultyLevel.Medium, DifficultyLevel.Hard, DifficultyLevel.Expert];

    public static GameSettings Settings(DifficultyLevel level) => GameSettings.ForLevel(level);

    public static int ScoreMultiplier(DifficultyLevel level) => level switch
    {
        DifficultyLevel.Custom or DifficultyLevel.Easy => 1,
        DifficultyLevel.Medium => 2,
        DifficultyLevel.Hard => 3,
        DifficultyLevel.Expert => 5,
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Неизвестный уровень."),
    };

    public static string DisplayName(DifficultyLevel level) => level switch
    {
        DifficultyLevel.Custom => "Свой",
        DifficultyLevel.Easy => "Лёгкий",
        DifficultyLevel.Medium => "Средний",
        DifficultyLevel.Hard => "Сложный",
        DifficultyLevel.Expert => "Эксперт",
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Неизвестный уровень."),
    };
}
