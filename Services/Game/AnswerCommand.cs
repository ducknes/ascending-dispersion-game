namespace ascending_dispersion_game.Services.Game;

public record AnswerCommand(Guid SessionId, int ExpectedVersion, IReadOnlyList<int>? Arrangement);
