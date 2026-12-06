namespace ascending_dispersion_game.ViewModels.Account;

/// <summary>Ограничения полей аккаунта в формах; общие для регистрации, профиля и (позже) админки.</summary>
public static class AccountLimits
{
    public const int NicknameMinLength = 3;
    public const int NicknameMaxLength = 32;
    public const int EmailMaxLength = 256;
    public const int PasswordMaxLength = 100;
}
