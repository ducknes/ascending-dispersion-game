using ascending_dispersion_game.Models;

namespace ascending_dispersion_game.ViewModels.Statistics;

/// <summary>Завершённая игра; только публичные данные.</summary>
public class GameHistoryItemViewModel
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
