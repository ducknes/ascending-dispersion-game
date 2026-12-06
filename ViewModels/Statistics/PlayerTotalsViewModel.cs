using ascending_dispersion_game.Services.Statistics;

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

    public static PlayerTotalsViewModel From(PlayerTotals totals) =>
        new()
        {
            Nickname = totals.Nickname,
            IsAccountDeleted = totals.IsAccountDeleted,
            Games = totals.Games,
            Solved = totals.Solved,
            Mistakes = totals.Mistakes,
            Score = totals.Score,
        };
}
