using ascending_dispersion_game.Services.Common;
using ascending_dispersion_game.Services.Statistics;

namespace ascending_dispersion_game.ViewModels.Statistics;

public class GeneralStatisticsViewModel
{
    public StatisticsQuery Filter { get; init; } = new();

    public PagedList<PlayerTotalsViewModel> Players { get; init; } = new();

    public PagedList<GameHistoryItemViewModel> History { get; init; } = new();

    public static GeneralStatisticsViewModel From(GeneralStatistics statistics) =>
        new()
        {
            Filter = statistics.Filter,
            Players = new PagedList<PlayerTotalsViewModel>
            {
                Items = statistics.Players.Items.Select(PlayerTotalsViewModel.From).ToList(),
                Page = statistics.Players.Page,
                TotalPages = statistics.Players.TotalPages,
            },
            History = new PagedList<GameHistoryItemViewModel>
            {
                Items = statistics.History.Items.Select(GameHistoryItemViewModel.From).ToList(),
                Page = statistics.History.Page,
                TotalPages = statistics.History.TotalPages,
            },
        };
}
