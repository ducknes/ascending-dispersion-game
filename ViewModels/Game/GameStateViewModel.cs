using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.Game;

namespace ascending_dispersion_game.ViewModels.Game;

/// <summary>
/// Состояние игры для браузера. Таймер считается от <see cref="ServerTime"/> и <see cref="Deadline"/>,
/// а не от часов компьютера. У завершённой игры набора нет — только итог.
/// </summary>
public class GameStateViewModel
{
    public Guid SessionId { get; init; }

    public int Version { get; init; }

    public DifficultyLevel Level { get; init; }

    public string LevelName { get; init; } = "";

    public int NumberCount { get; init; }

    public int MinNumber { get; init; }

    public int MaxNumber { get; init; }

    public int DurationSeconds { get; init; }

    public int PenaltySeconds { get; init; }

    public int BonusSeconds { get; init; }

    public bool CloseNumbers { get; init; }

    public IReadOnlyList<int> Numbers { get; init; } = [];

    public int SolvedCount { get; init; }

    public int MistakeCount { get; init; }

    public int Score { get; init; }

    public DateTimeOffset ServerTime { get; init; }

    public DateTimeOffset Deadline { get; init; }

    public bool IsFinished { get; init; }

    public GameEndReason? EndReason { get; init; }

    /// <summary>Итог обработки проверки; <c>null</c> для запросов состояния.</summary>
    public AnswerOutcome? Outcome { get; init; }

    public static GameStateViewModel From(GameState state) =>
        new()
        {
            SessionId = state.SessionId,
            Version = state.Version,
            Level = state.Level,
            LevelName = state.LevelName,
            NumberCount = state.NumberCount,
            MinNumber = state.MinNumber,
            MaxNumber = state.MaxNumber,
            DurationSeconds = state.DurationSeconds,
            PenaltySeconds = state.PenaltySeconds,
            BonusSeconds = state.BonusSeconds,
            CloseNumbers = state.CloseNumbers,
            Numbers = state.Numbers,
            SolvedCount = state.SolvedCount,
            MistakeCount = state.MistakeCount,
            Score = state.Score,
            ServerTime = state.ServerTime,
            Deadline = state.Deadline,
            IsFinished = state.IsFinished,
            EndReason = state.EndReason,
            Outcome = state.Outcome,
        };
}
