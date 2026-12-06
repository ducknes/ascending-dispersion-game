namespace ascending_dispersion_game.Services.Game;

/// <summary>Проверка расстановки игрока против выданного сервером набора.</summary>
public static class GameRules
{
    public static readonly TimeSpan MistakePenalty = TimeSpan.FromSeconds(5);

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
