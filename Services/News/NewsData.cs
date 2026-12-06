namespace ascending_dispersion_game.Services.News;

public record NewsPostData(string Title, string Body);

public record NewsItem
{
    public int Id { get; init; }

    public string Title { get; init; } = "";

    public string Body { get; init; } = "";

    public DateTimeOffset PublishedAt { get; init; }

    public string AuthorNickname { get; init; } = "";
}
