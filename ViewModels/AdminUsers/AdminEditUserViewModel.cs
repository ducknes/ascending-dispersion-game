using System.ComponentModel.DataAnnotations;
using ascending_dispersion_game.ViewModels.Account;

namespace ascending_dispersion_game.ViewModels.AdminUsers;

/// <summary>Правка пользователя администратором: поля профиля и справочный признак подтверждения email.</summary>
public class AdminEditUserViewModel : EditProfileViewModel
{
    [Display(Name = "Email подтверждён")]
    public bool EmailConfirmed { get; set; }
}
