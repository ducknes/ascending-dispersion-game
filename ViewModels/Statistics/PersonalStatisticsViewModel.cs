namespace ascending_dispersion_game.ViewModels.Statistics;

public class PersonalStatisticsViewModel
{
    public int Games { get; init; }

    public int Solved { get; init; }

    public int Mistakes { get; init; }

    public int Score { get; init; }

    public PagedList<GameHistoryItemViewModel> History { get; init; } = new();
}
