using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.Statistics;

namespace ascending_dispersion_game.ViewModels.Statistics;

/// <summary>Фильтры общей статистики из строки запроса.</summary>
public class StatisticsFilterInputModel
{
    public string? Player { get; set; }

    public DifficultyLevel? Level { get; set; }

    public StatisticsQuery ToQuery() => new(Player, Level);
}
