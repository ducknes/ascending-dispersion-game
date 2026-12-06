using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.Common;

namespace ascending_dispersion_game.Services.Statistics;

/// <summary>Итоги игрока по завершённым играм.</summary>
public record PlayerTotals
{
    public string Nickname { get; init; } = "";

    public bool IsAccountDeleted { get; init; }

    public int Games { get; init; }

    public int Solved { get; init; }

    public int Mistakes { get; init; }

    public int Score { get; init; }
}

/// <summary>Завершённая игра; только публичные данные.</summary>
public record GameHistoryItem
{
    public string Nickname { get; init; } = "";

    public bool IsAccountDeleted { get; init; }

    public DifficultyLevel Level { get; init; }

    public int NumberCount { get; init; }

    public int MinNumber { get; init; }

    public int MaxNumber { get; init; }

    public int DurationSeconds { get; init; }

    public DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset FinishedAt { get; init; }

    public GameEndReason EndReason { get; init; }

    public int SolvedCount { get; init; }

    public int MistakeCount { get; init; }

    public int Score { get; init; }
}

public record PersonalStatistics
{
    public int Games { get; init; }

    public int Solved { get; init; }

    public int Mistakes { get; init; }

    public int Score { get; init; }

    public PagedList<GameHistoryItem> History { get; init; } = new();
}

public record GeneralStatistics
{
    public StatisticsQuery Filter { get; init; } = new();

    public PagedList<PlayerTotals> Players { get; init; } = new();

    public PagedList<GameHistoryItem> History { get; init; } = new();
}
