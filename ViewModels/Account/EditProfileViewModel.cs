using System.ComponentModel.DataAnnotations;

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
}
