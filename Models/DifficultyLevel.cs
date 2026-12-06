namespace ascending_dispersion_game.Models;

/// <summary>Уровень сложности. Значения хранятся в БД, поэтому заданы явно и не меняются.</summary>
public enum DifficultyLevel
{
    Custom = 0,
    Easy = 1,
    Medium = 2,
    Hard = 3,
    Expert = 4,
}
