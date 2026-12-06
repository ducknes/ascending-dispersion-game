namespace ascending_dispersion_game.Models;

/// <summary>
/// Игра пользователя. Сервер — источник истины: набор, счётчики и дедлайн хранятся здесь,
/// а не принимаются от браузера. Активна, пока <see cref="FinishedAt"/> не задан.
/// </summary>
public class GameSession
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = "";

    public ApplicationUser User { get; set; } = null!;

    public DifficultyLevel Level { get; set; }

    public int NumberCount { get; set; }

    public int MinNumber { get; set; }

    public int MaxNumber { get; set; }

    public int DurationSeconds { get; set; }

    public int PenaltySeconds { get; set; }

    public int BonusSeconds { get; set; }

    public bool CloseNumbers { get; set; }

    /// <summary>Очки за игру; считает сервер, не ниже 0.</summary>
    public int Score { get; set; }

    /// <summary>Текущий набор в порядке выдачи игроку.</summary>
    public int[] CurrentNumbers { get; set; } = [];

    public DateTimeOffset StartedAt { get; set; }

    /// <summary>Момент окончания игры; штраф за ошибку сдвигает его на более ранний.</summary>
    public DateTimeOffset Deadline { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }

    public GameEndReason? EndReason { get; set; }

    public int SolvedCount { get; set; }

    public int MistakeCount { get; set; }

    /// <summary>Версия состояния: меняется при каждой принятой проверке, отсекает повторные запросы.</summary>
    public int Version { get; set; }

    /// <summary>Настройки игры из полей сессии; готовый уровень восстанавливается через <see cref="GameSettings.ForLevel"/>.</summary>
    public GameSettings ToSettings() => Level == DifficultyLevel.Custom
        ? GameSettings.Custom(NumberCount, MinNumber, MaxNumber, DurationSeconds, PenaltySeconds, BonusSeconds, CloseNumbers)
        : GameSettings.ForLevel(Level);
}

public enum GameEndReason
{
    TimeExpired = 1,
    Banned = 2,
    Deleted = 3,
    RoleChanged = 4,
}
