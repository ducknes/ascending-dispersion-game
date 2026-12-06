namespace ascending_dispersion_game.ViewModels.Statistics;

public class GeneralStatisticsViewModel
{
    public StatisticsFilter Filter { get; init; } = new();

    public PagedList<PlayerTotalsViewModel> Players { get; init; } = new();

    public PagedList<GameHistoryItemViewModel> History { get; init; } = new();
}
