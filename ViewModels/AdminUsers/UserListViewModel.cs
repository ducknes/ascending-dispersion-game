using ascending_dispersion_game.Services.Administration;
using ascending_dispersion_game.Services.Common;

namespace ascending_dispersion_game.ViewModels.AdminUsers;

public class UserListViewModel
{
    public string? Search { get; init; }

    public PagedList<UserListItemViewModel> Users { get; init; } = new();

    /// <summary>Администратор, открывший список: над своим аккаунтом действий нет.</summary>
    public required string ActorId { get; init; }

    public static UserListViewModel From(string? search, PagedList<UserSummary> users, string actorId) =>
        new()
        {
            Search = search,
            ActorId = actorId,
            Users = new PagedList<UserListItemViewModel>
            {
                Items = users.Items.Select(UserListItemViewModel.From).ToList(),
                Page = users.Page,
                TotalPages = users.TotalPages,
            },
        };
}
