using System.ComponentModel.DataAnnotations;
using ascending_dispersion_game.Services.Accounts;

namespace ascending_dispersion_game.ViewModels.Account;

public class EditProfileViewModel
{
    [Required(ErrorMessage = "Укажите ник.")]
    [StringLength(AccountLimits.NicknameMaxLength, MinimumLength = AccountLimits.NicknameMinLength,
        ErrorMessage = "Ник — от {2} до {1} символов.")]
    [Display(Name = "Ник")]
    public string Nickname { get; set; } = "";

    [Required(ErrorMessage = "Укажите email.")]
    [EmailAddress(ErrorMessage = "Некорректный email.")]
    [StringLength(AccountLimits.EmailMaxLength)]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    public static EditProfileViewModel From(ProfileData profile) =>
        new() { Nickname = profile.Nickname, Email = profile.Email };

    public ProfileData ToProfileData() => new(Nickname, Email);
}
