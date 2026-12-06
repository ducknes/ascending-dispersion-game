using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.Administration;
using ascending_dispersion_game.ViewModels.Account;
using ascending_dispersion_game.ViewModels.AdminUsers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ascending_dispersion_game.Controllers;

/// <summary>
/// Управление пользователями. Над другим администратором — только смена роли, над собой — ничего;
/// остальные действия над администраторами дают 404.
/// </summary>
[Authorize(Roles = Roles.Admin)]
public class AdminUsersController(IUserAdministrationService admin, UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index(string? search, int page = 1) =>
        View(UserListViewModel.From(search, await admin.ListAsync(search, page), users.GetUserId(User)!));

    public IActionResult Create() => View(new RegisterViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(RegisterViewModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await admin.CreateAsync(input.ToCommand());
        return Done(result, $"Пользователь {input.Nickname.Trim()} создан.") ?? View(input);
    }

    public async Task<IActionResult> Edit(string id) =>
        await admin.GetProfileAsync(id) is { } profile ? View(AdminEditUserViewModel.From(profile)) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Edit(string id, AdminEditUserViewModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await admin.UpdateProfileAsync(id, input.ToUpdate());
        return result is null ? NotFound() : Done(result, "Данные пользователя сохранены.") ?? View(input);
    }

    public Task<IActionResult> ResetPassword(string id) => ViewForUserAsync(id, new ResetPasswordViewModel());

    [HttpPost]
    public async Task<IActionResult> ResetPassword(string id, ResetPasswordViewModel input)
    {
        if (!ModelState.IsValid)
        {
            return await ViewForUserAsync(id, input);
        }

        var result = await admin.ResetPasswordAsync(id, input.ToPasswordReset());
        return result is null ? NotFound() : Done(result, "Пароль установлен.") ?? await ViewForUserAsync(id, input);
    }

    /// <summary>При действующем бане форма открывается с его сроком и причиной: их можно изменить.</summary>
    public async Task<IActionResult> Ban(string id)
    {
        if (await admin.GetAsync(id) is not { } user)
        {
            return NotFound();
        }

        ViewData["TargetUser"] = UserListItemViewModel.From(user);
        return View(BanViewModel.From(user));
    }

    [HttpPost]
    public async Task<IActionResult> Ban(string id, BanViewModel input)
    {
        if (!ModelState.IsValid)
        {
            return await ViewForUserAsync(id, input);
        }

        var result = await admin.BanAsync(id, input.ToCommand());
        return result is null ? NotFound() : Done(result, "Пользователь забанен.") ?? await ViewForUserAsync(id, input);
    }

    [HttpPost]
    public async Task<IActionResult> Unban(string id) =>
        await admin.UnbanAsync(id) is { } result ? Done(result, "Бан снят.") ?? Failed(result) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Unlock(string id) =>
        await admin.UnlockAsync(id) is { } result ? Done(result, "Блокировка входа снята.") ?? Failed(result) : NotFound();

    [HttpPost]
    public async Task<IActionResult> ChangeRole(string id, string role)
    {
        if (role is not (Roles.Admin or Roles.User))
        {
            return BadRequest();
        }

        var message = role == Roles.Admin ? "Пользователь стал администратором." : "Администратор стал пользователем.";
        return await admin.ChangeRoleAsync(users.GetUserId(User)!, id, role) is { } result
            ? Done(result, message) ?? Failed(result)
            : NotFound();
    }

    /// <summary>Страница подтверждения; само удаление — только POST.</summary>
    public async Task<IActionResult> Delete(string id) =>
        await admin.GetAsync(id) is { } user ? View(UserListItemViewModel.From(user)) : NotFound();

    [HttpPost]
    [ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(string id) =>
        await admin.DeleteAsync(id) is { } result ? Done(result, "Аккаунт скрыт.") ?? Failed(result) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Restore(string id) =>
        await admin.RestoreAsync(id) is { } result ? Done(result, "Аккаунт восстановлен.") ?? Failed(result) : NotFound();

    // Страницы действий показывают, над кем действие выполняется.
    private async Task<IActionResult> ViewForUserAsync(string id, object model)
    {
        if (await admin.GetAsync(id) is not { } user)
        {
            return NotFound();
        }

        ViewData["TargetUser"] = UserListItemViewModel.From(user);
        return View(model);
    }

    /// <summary>Успех — к списку с сообщением; иначе ошибки в ModelState и <c>null</c>, чтобы показать форму снова.</summary>
    private IActionResult? Done(IdentityResult result, string message)
    {
        if (result.Succeeded)
        {
            TempData["Message"] = message;
            return RedirectToAction(nameof(Index));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError("", error.Description);
        }

        return null;
    }

    // Действия без формы: ошибку (например, конфликт параллельного изменения) показываем над списком.
    private IActionResult Failed(IdentityResult result)
    {
        TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(Index));
    }
}
