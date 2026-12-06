using ascending_dispersion_game.Models;

namespace ascending_dispersion_game.Services.Game;

/// <summary>
/// Проверка расстановки игрока, начисление очков, штраф и бонус по времени. Класс статический:
/// функции детерминированы и не имеют зависимостей, подменять их в тестах не нужно.
/// </summary>
public static class GameRules
{
    public static int PointsForCorrect(GameSettings s) =>
        s.NumberCount * DifficultyPresets.ScoreMultiplier(s.Level);

    /// <summary>Счёт не опускается ниже 0.</summary>
    public static int ApplyMistake(int score, GameSettings s) =>
        Math.Max(0, score - DifficultyPresets.ScoreMultiplier(s.Level));

    /// <summary>Оставшееся время после бонуса не больше стартовой длительности уровня.</summary>
    public static DateTimeOffset ApplyBonus(DateTimeOffset deadline, DateTimeOffset now, GameSettings s)
    {
        var withBonus = deadline.AddSeconds(s.BonusSeconds);
        var limit = now.AddSeconds(s.DurationSeconds);
        return withBonus < limit ? withBonus : limit;
    }

    public static DateTimeOffset ApplyPenalty(DateTimeOffset deadline, GameSettings s) =>
        deadline.AddSeconds(-s.PenaltySeconds);

    /// <summary>
    /// <see cref="AnswerCheck.InvalidComposition"/> — расстановка не является перестановкой набора
    /// (пропуски, дубликаты, чужие числа); такой ответ не штрафуется.
    /// </summary>
    public static AnswerCheck Check(IReadOnlyList<int> puzzle, IReadOnlyList<int>? arrangement)
    {
        if (arrangement is null || arrangement.Count != puzzle.Count || !arrangement.Order().SequenceEqual(puzzle.Order()))
        {
            return AnswerCheck.InvalidComposition;
        }

        return IsAscending(arrangement) ? AnswerCheck.Correct : AnswerCheck.WrongOrder;
    }

    public static bool IsAscending(IReadOnlyList<int> numbers)
    {
        for (var i = 1; i < numbers.Count; i++)
        {
            if (numbers[i - 1] >= numbers[i])
            {
                return false;
            }
        }

        return true;
    }
}

public enum AnswerCheck
{
    Correct,
    WrongOrder,
    InvalidComposition,
}
