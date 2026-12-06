using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.Statistics;

namespace ascending_dispersion_game.ViewModels.Statistics;

public class RatingViewModel
{
    public DifficultyLevel Level { get; init; }

    public PagedList<RatingEntry> Entries { get; init; } = new();
}
