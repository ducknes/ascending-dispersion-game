using ascending_dispersion_game.Models;

namespace ascending_dispersion_game.Services.Game;

public interface IPuzzleGenerator
{
    int[] Generate(GameSettings settings);
}

/// <summary>Генерирует набор заданий: уникальные числа из 1..MaxNumber в случайном порядке.</summary>
public class PuzzleGenerator(Random random) : IPuzzleGenerator
{
    public int[] Generate(GameSettings settings)
    {
        // shortcut: тасуется весь диапазон (≤ 999 чисел) — дёшево; при росте максимума брать выборку без полного массива.
        var pool = Enumerable.Range(1, settings.MaxNumber).ToArray();
        random.Shuffle(pool);
        var numbers = pool[..settings.NumberCount];

        // Уже упорядоченный набор решался бы без действий игрока.
        if (GameRules.IsAscending(numbers))
        {
            (numbers[0], numbers[1]) = (numbers[1], numbers[0]);
        }

        return numbers;
    }
}
