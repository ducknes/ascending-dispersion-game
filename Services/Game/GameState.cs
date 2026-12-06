using ascending_dispersion_game.Models;

namespace ascending_dispersion_game.Services.Game;

/// <summary>Состояние игры на момент <see cref="ServerTime"/>. У завершённой игры набора нет — только итог.</summary>
public record GameState(
    Guid SessionId,
    int Version,
    DifficultyLevel Level,
    string LevelName,
    int NumberCount,
    int MinNumber,
    int MaxNumber,
    int DurationSeconds,
    int PenaltySeconds,
    int BonusSeconds,
    bool CloseNumbers,
    IReadOnlyList<int> Numbers,
    int SolvedCount,
    int MistakeCount,
    int Score,
    DateTimeOffset ServerTime,
    DateTimeOffset Deadline,
    bool IsFinished,
    GameEndReason? EndReason,
    AnswerOutcome? Outcome);

public enum AnswerOutcome
{
    Correct,
    WrongOrder,
    /// <summary>Расстановка не является перестановкой набора; ничего не изменено.</summary>
    InvalidComposition,
    /// <summary>Версия устарела (повтор или другая вкладка); ничего не изменено.</summary>
    Stale,
    /// <summary>Игра уже завершена; ответ не засчитан.</summary>
    Finished,
}
