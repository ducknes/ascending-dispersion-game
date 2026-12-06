using System.Diagnostics;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.News;
using ascending_dispersion_game.ViewModels.News;
using Microsoft.AspNetCore.Mvc;

namespace ascending_dispersion_game.Controllers;

/// <summary>Лента новостей на главной и общая страница ошибок.</summary>
public class HomeController(INewsService news) : Controller
{
    public async Task<IActionResult> Index(int page = 1) => View(NewsPageViewModel.From(await news.GetPageAsync(page)));

    // Не кэшируем: страница ошибки показывает идентификатор конкретного запроса.
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
