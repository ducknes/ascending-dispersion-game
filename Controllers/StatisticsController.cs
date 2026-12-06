using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services;
using ascending_dispersion_game.ViewModels.Statistics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ascending_dispersion_game.Controllers;

/// <summary>Статистика только для вошедших; бан её не закрывает. Личная — только у игроков: админ не играет.</summary>
[Authorize]
public class StatisticsController(StatisticsService statistics, UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index(StatisticsFilterInputModel filter, int playersPage = 1, int page = 1) =>
        View(await statistics.GetGeneralAsync(filter.ToQuery(), playersPage, page));

    /// <summary>Только готовые уровни: «Свой» и неизвестные значения ведут на «Лёгкий».</summary>
    public async Task<IActionResult> Rating(DifficultyLevel level = DifficultyLevel.Easy, int page = 1)
    {
        if (!DifficultyPresets.Rated.Contains(level))
        {
            return RedirectToAction(nameof(Rating), new { level = DifficultyLevel.Easy });
        }

        return View(new RatingViewModel { Level = level, Entries = await statistics.GetRatingAsync(level, page) });
    }

    [Authorize(Roles = Roles.User)]
    public async Task<IActionResult> My(int page = 1) =>
        View(await statistics.GetPersonalAsync(users.GetUserId(User)!, page));
}
