using Microsoft.AspNetCore.Identity;

namespace ascending_dispersion_game.Services.Accounts;

/// <summary>Русские тексты ошибок Identity, которые видит пользователь в формах.</summary>
public class RussianIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError() => Error(nameof(DefaultError), "Неизвестная ошибка.");

    public override IdentityError ConcurrencyFailure() =>
        Error(nameof(ConcurrencyFailure), "Данные аккаунта изменились. Обновите страницу и повторите.");

    public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "Неверный пароль.");

    public override IdentityError InvalidUserName(string? userName) =>
        Error(nameof(InvalidUserName), "Ник может содержать только буквы, цифры и символы - . _ @ +.");

    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), "Некорректный email.");

    public override IdentityError DuplicateUserName(string userName) =>
        Error(nameof(DuplicateUserName), $"Ник «{userName}» уже занят.");

    public override IdentityError DuplicateEmail(string email) =>
        Error(nameof(DuplicateEmail), $"Email «{email}» уже занят.");

    public override IdentityError PasswordTooShort(int length) =>
        Error(nameof(PasswordTooShort), $"Пароль должен быть не короче {length} символов.");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        Error(nameof(PasswordRequiresUniqueChars), $"Пароль должен содержать не менее {uniqueChars} разных символов.");

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        Error(nameof(PasswordRequiresNonAlphanumeric), "Пароль должен содержать хотя бы один спецсимвол.");

    public override IdentityError PasswordRequiresDigit() =>
        Error(nameof(PasswordRequiresDigit), "Пароль должен содержать хотя бы одну цифру.");

    public override IdentityError PasswordRequiresLower() =>
        Error(nameof(PasswordRequiresLower), "Пароль должен содержать хотя бы одну строчную латинскую букву.");

    public override IdentityError PasswordRequiresUpper() =>
        Error(nameof(PasswordRequiresUpper), "Пароль должен содержать хотя бы одну заглавную латинскую букву.");

    private static IdentityError Error(string code, string description) =>
        new() { Code = code, Description = description };
}
