using System.ComponentModel.DataAnnotations;
using ascending_dispersion_game.Services.Accounts;

namespace ascending_dispersion_game.ViewModels.Account;

public class LoginViewModel
{
    [Required(ErrorMessage = "Укажите email.")]
    [EmailAddress(ErrorMessage = "Некорректный email.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Укажите пароль.")]
    [DataType(DataType.Password)]
    [Display(Name = "Пароль")]
    public string Password { get; set; } = "";

    [Display(Name = "Запомнить меня")]
    public bool RememberMe { get; set; }

    public LoginCommand ToCommand() => new(Email, Password, RememberMe);
}
