namespace ascending_dispersion_game.ViewModels.Statistics;

/// <summary>Фильтры общей статистики из строки запроса; пустое поле — без ограничения.</summary>
public class StatisticsFilter
{
    /// <summary>Публичный ник, точное совпадение без учёта регистра.</summary>
    public string? Player { get; set; }

    public int? NumberCount { get; set; }

    public int? MaxNumber { get; set; }

    public int? DurationSeconds { get; set; }
}
