namespace ascending_dispersion_game.Models;

/// <summary>Новость: обычный текст, автор и дата назначаются сервером.</summary>
public class NewsPost
{
    public const int TitleMaxLength = 200;
    public const int BodyMaxLength = 10_000;

    public int Id { get; set; }

    public string Title { get; set; } = "";

    public string Body { get; set; } = "";

    public DateTimeOffset PublishedAt { get; set; }

    public string AuthorId { get; set; } = "";

    public ApplicationUser Author { get; set; } = null!;
}
