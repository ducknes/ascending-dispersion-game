namespace ascending_dispersion_game.ViewModels.Statistics;

public class PagedList<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];

    /// <summary>Номер страницы с 1.</summary>
    public int Page { get; init; }

    public int TotalPages { get; init; }
}
