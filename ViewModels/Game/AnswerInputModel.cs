using ascending_dispersion_game.Services.Game;

namespace ascending_dispersion_game.ViewModels.Game;

/// <summary>Запрос проверки: только сессия, ожидаемая версия и расстановка. Счёт и время от браузера не принимаются.</summary>
public class AnswerInputModel
{
    public Guid SessionId { get; set; }

    public int ExpectedVersion { get; set; }

    public int[]? Arrangement { get; set; }

    public AnswerCommand ToCommand() => new(SessionId, ExpectedVersion, Arrangement);
}
