using ascending_dispersion_game.Services.Common;
using ascending_dispersion_game.Services.News;

namespace ascending_dispersion_game.ViewModels.News;

public class NewsPageViewModel
{
    public IReadOnlyList<NewsItemViewModel> Items { get; init; } = [];

    /// <summary>Номер страницы с 1.</summary>
    public int Page { get; init; }

    public int TotalPages { get; init; }

    public static NewsPageViewModel From(PagedList<NewsItem> page) =>
        new()
        {
            Items = page.Items.Select(NewsItemViewModel.From).ToList(),
            Page = page.Page,
            TotalPages = page.TotalPages,
        };
}
