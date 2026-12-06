using ascending_dispersion_game.Services.Common;
using ascending_dispersion_game.Services.Statistics;

namespace ascending_dispersion_game.ViewModels.Statistics;

public class PersonalStatisticsViewModel
{
    public int Games { get; init; }

    public int Solved { get; init; }

    public int Mistakes { get; init; }

    public int Score { get; init; }

    public PagedList<GameHistoryItemViewModel> History { get; init; } = new();

    public static PersonalStatisticsViewModel From(PersonalStatistics statistics) =>
        new()
        {
            Games = statistics.Games,
            Solved = statistics.Solved,
            Mistakes = statistics.Mistakes,
            Score = statistics.Score,
            History = new PagedList<GameHistoryItemViewModel>
            {
                Items = statistics.History.Items.Select(GameHistoryItemViewModel.From).ToList(),
                Page = statistics.History.Page,
                TotalPages = statistics.History.TotalPages,
            },
        };
}
