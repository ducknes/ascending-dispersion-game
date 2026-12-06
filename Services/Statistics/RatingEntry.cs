namespace ascending_dispersion_game.Services.Statistics;

/// <summary>Строка рейтинга уровня: лучший счёт игрока за одну игру и когда он впервые набран.</summary>
public record RatingEntry
{
    public int Place { get; init; }

    public required string Nickname { get; init; }

    public bool IsAccountDeleted { get; init; }

    public int BestScore { get; init; }

    public DateTimeOffset AchievedAt { get; init; }

    /// <summary>Завершённых игр игрока на этом уровне.</summary>
    public int Games { get; init; }
}
