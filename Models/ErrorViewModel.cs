namespace ascending_dispersion_game.Models;

/// <summary>Данные страницы ошибки: идентификатор запроса для поиска в логах.</summary>
public class ErrorViewModel
{
    public string? RequestId { get; init; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
