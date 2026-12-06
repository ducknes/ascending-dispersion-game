namespace ascending_dispersion_game.ViewModels.Statistics;

/// <summary>Итоги игрока по завершённым играм.</summary>
public class PlayerTotalsViewModel
{
    public string Nickname { get; init; } = "";

    public bool IsAccountDeleted { get; init; }

    public int Games { get; init; }

    public int Solved { get; init; }

    public int Mistakes { get; init; }

    public int Score { get; init; }
}
