using System.ComponentModel.DataAnnotations;
using ascending_dispersion_game.Services.Accounts;

namespace ascending_dispersion_game.ViewModels.Account;

public class RegisterViewModel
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

    [Required(ErrorMessage = "Укажите пароль.")]
    [DataType(DataType.Password)]
    [StringLength(AccountLimits.PasswordMaxLength)]
    [Display(Name = "Пароль")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Повторите пароль.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Пароли не совпадают.")]
    [Display(Name = "Подтверждение пароля")]
    public string ConfirmPassword { get; set; } = "";

    public RegisterCommand ToCommand() => new(Nickname, Email, Password);
}
