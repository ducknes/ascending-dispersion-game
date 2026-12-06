using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.Common;
using ascending_dispersion_game.Services.Statistics;

namespace ascending_dispersion_game.ViewModels.Statistics;

public class RatingViewModel
{
    public DifficultyLevel Level { get; init; }

    public PagedList<RatingEntry> Entries { get; init; } = new();

    public static RatingViewModel From(DifficultyLevel level, PagedList<RatingEntry> entries) =>
        new() { Level = level, Entries = entries };
}
