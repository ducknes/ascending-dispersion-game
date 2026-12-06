using ascending_dispersion_game.Services.News;

namespace ascending_dispersion_game.ViewModels.News;

public class NewsItemViewModel
{
    public int Id { get; init; }

    public string Title { get; init; } = "";

    public string Body { get; init; } = "";

    public DateTimeOffset PublishedAt { get; init; }

    public string AuthorNickname { get; init; } = "";

    public static NewsItemViewModel From(NewsItem item) =>
        new()
        {
            Id = item.Id,
            Title = item.Title,
            Body = item.Body,
            PublishedAt = item.PublishedAt,
            AuthorNickname = item.AuthorNickname,
        };
}
