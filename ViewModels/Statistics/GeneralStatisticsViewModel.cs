using ascending_dispersion_game.Services.Statistics;

namespace ascending_dispersion_game.ViewModels.Statistics;

public class GeneralStatisticsViewModel
{
    public StatisticsQuery Filter { get; init; } = new();

    public PagedList<PlayerTotalsViewModel> Players { get; init; } = new();

    public PagedList<GameHistoryItemViewModel> History { get; init; } = new();
}
