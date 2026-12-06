using ascending_dispersion_game.Services.Accounts;
using ascending_dispersion_game.ViewModels.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ascending_dispersion_game.Controllers;

/// <summary>Регистрация, вход, выход и личный кабинет.</summary>
[Authorize]
public class AccountController(IAccountService accounts) : Controller
{
    public async Task<IActionResult> Index() => View(AccountDetailsViewModel.From(await accounts.GetDetailsAsync(User)));

    [AllowAnonymous]
    public IActionResult Register() => View(new RegisterViewModel());

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await accounts.RegisterAsync(input.ToCommand());
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(input);
        }

        return RedirectToAction(nameof(Index));
    }

    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel input, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        if (!await accounts.LoginAsync(input.ToCommand()))
        {
            ModelState.AddModelError("", "Неверный email или пароль либо вход временно заблокирован. Попробуйте позже.");
            return View(input);
        }

        // Только локальный адрес: иначе ссылка на вход может увести на чужой сайт.
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await accounts.LogoutAsync();
        return RedirectToAction("Index", "Home");
    }

    public async Task<IActionResult> Edit() => View(EditProfileViewModel.From(await accounts.GetProfileAsync(User)));

    [HttpPost]
    public async Task<IActionResult> Edit(EditProfileViewModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await accounts.UpdateProfileAsync(User, input.ToProfileData());
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(input);
        }

        TempData["Message"] = "Профиль сохранён.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await accounts.ChangePasswordAsync(User, input.ToPasswordChange());
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(input);
        }

        TempData["Message"] = "Пароль изменён.";
        return RedirectToAction(nameof(Index));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError("", error.Description);
        }
    }
}
