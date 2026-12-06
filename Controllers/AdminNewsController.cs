using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.News;
using ascending_dispersion_game.ViewModels.AdminNews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ascending_dispersion_game.Controllers;

/// <summary>Публикация, изменение и удаление новостей. Список — общая лента на главной.</summary>
[Authorize(Roles = Roles.Admin)]
public class AdminNewsController(INewsService news, UserManager<ApplicationUser> users) : Controller
{
    public IActionResult Create() => View(new NewsPostInputModel());

    [HttpPost]
    public async Task<IActionResult> Create(NewsPostInputModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        await news.CreateAsync(input.ToData(), users.GetUserId(User)!);
        return Done("Новость опубликована.");
    }

    public async Task<IActionResult> Edit(int id) =>
        await news.GetInputAsync(id) is { } input ? View(NewsPostInputModel.From(input)) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Edit(int id, NewsPostInputModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        return await news.UpdateAsync(id, input.ToData()) ? Done("Новость сохранена.") : NotFound();
    }

    /// <summary>Страница подтверждения; само удаление — только POST.</summary>
    public async Task<IActionResult> Delete(int id) =>
        await news.GetInputAsync(id) is { } input ? View(NewsPostInputModel.From(input)) : NotFound();

    [HttpPost]
    [ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(int id) =>
        await news.DeleteAsync(id) ? Done("Новость удалена.") : NotFound();

    private RedirectToActionResult Done(string message)
    {
        TempData["Message"] = message;
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }
}
