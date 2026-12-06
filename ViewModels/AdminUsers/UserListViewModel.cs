using ascending_dispersion_game.ViewModels.Statistics;

namespace ascending_dispersion_game.ViewModels.AdminUsers;

public class UserListViewModel
{
    public string? Search { get; init; }

    public PagedList<UserListItemViewModel> Users { get; init; } = new();

    /// <summary>Администратор, открывший список: над своим аккаунтом действий нет.</summary>
    public required string ActorId { get; init; }
}
