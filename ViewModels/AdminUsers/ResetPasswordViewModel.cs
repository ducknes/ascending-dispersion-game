using System.ComponentModel.DataAnnotations;
using ascending_dispersion_game.Services.Administration;
using ascending_dispersion_game.ViewModels.Account;

namespace ascending_dispersion_game.ViewModels.AdminUsers;

public class ResetPasswordViewModel
{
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

    public PasswordReset ToPasswordReset() => new(NewPassword);
}
