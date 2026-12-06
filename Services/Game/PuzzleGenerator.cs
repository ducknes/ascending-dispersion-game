using ascending_dispersion_game.Models;

namespace ascending_dispersion_game.Services.Game;

public interface IPuzzleGenerator
{
    int[] Generate(GameSettings settings);
}

/// <summary>
/// Генерирует набор заданий: уникальные числа из MinNumber..MaxNumber в случайном порядке.
/// В режиме «близких чисел» они берутся из случайного окна шириной 2 × NumberCount.
/// </summary>
public class PuzzleGenerator(Random random) : IPuzzleGenerator
{
    public int[] Generate(GameSettings settings)
    {
        var start = settings.MinNumber;
        var width = settings.MaxNumber - settings.MinNumber + 1;
        if (settings.CloseNumbers)
        {
            width = Math.Min(2 * settings.NumberCount, width);
            start = random.Next(settings.MinNumber, settings.MaxNumber - width + 2);
        }

        // shortcut: тасуется всё окно (≤ 1999 чисел) — дёшево; при росте диапазона брать выборку без полного массива.
        var pool = Enumerable.Range(start, width).ToArray();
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
