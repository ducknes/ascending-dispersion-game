using ascending_dispersion_game.Models;

namespace ascending_dispersion_game.Services.Statistics;

/// <summary>Фильтры общей статистики; пустое поле — без ограничения. Ник — точное совпадение без учёта регистра.</summary>
public record StatisticsQuery(string? Player = null, DifficultyLevel? Level = null);
