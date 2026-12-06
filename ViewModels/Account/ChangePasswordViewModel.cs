using System.ComponentModel.DataAnnotations;
using ascending_dispersion_game.Services.Accounts;

namespace ascending_dispersion_game.ViewModels.Account;

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Укажите текущий пароль.")]
    [DataType(DataType.Password)]
    [Display(Name = "Текущий пароль")]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = "Укажите новый пароль.")]
    [DataType(DataType.Password)]
    [StringLength(AccountLimits.PasswordMaxLength)]
    [Display(Name = "Новый пароль")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Повторите новый пароль.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Пароли не совпадают.")]
    [Display(Name = "Подтверждение нового пароля")]
    public string ConfirmNewPassword { get; set; } = "";

    public PasswordChange ToPasswordChange() => new(CurrentPassword, NewPassword);
}
