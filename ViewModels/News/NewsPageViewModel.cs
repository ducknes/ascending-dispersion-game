namespace ascending_dispersion_game.ViewModels.News;

public class NewsPageViewModel
{
    public IReadOnlyList<NewsItemViewModel> Items { get; init; } = [];

    /// <summary>Номер страницы с 1.</summary>
    public int Page { get; init; }

    public int TotalPages { get; init; }
}
