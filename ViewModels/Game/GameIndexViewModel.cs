using ascending_dispersion_game.Services.Game;

namespace ascending_dispersion_game.ViewModels.Game;

/// <summary>Страница новой игры: форма настроек и доступность игры (бан).</summary>
public class GameIndexViewModel
{
    public required GameSettingsInputModel Settings { get; init; }

    public required PlayAvailability Availability { get; init; }
}
