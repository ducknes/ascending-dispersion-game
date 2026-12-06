using System.Diagnostics;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services;
using Microsoft.AspNetCore.Mvc;

namespace ascending_dispersion_game.Controllers;

/// <summary>Лента новостей на главной и общая страница ошибок.</summary>
public class HomeController(NewsService news) : Controller
{
    public async Task<IActionResult> Index(int page = 1) => View(await news.GetPageAsync(page));

    // Не кэшируем: страница ошибки показывает идентификатор конкретного запроса.
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
