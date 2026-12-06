using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.Game;
using ascending_dispersion_game.ViewModels.Game;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ascending_dispersion_game.Controllers;

/// <summary>Игра. Только роль User: администратор не играет; бан и скрытие проверяет сервис под блокировкой.</summary>
[Authorize(Roles = Roles.User)]
public class GameController(IGameService games, UserManager<ApplicationUser> users) : Controller
{
    private const string CannotPlay = "Игра недоступна: аккаунт забанен.";

    /// <summary>Идущая игра (в том числе из другой вкладки или после обновления) либо форма настроек.</summary>
    public async Task<IActionResult> Index() =>
        await games.GetActiveAsync(UserId) is { } state
            ? View("Play", GameStateViewModel.From(state))
            : View(new GameSettingsInputModel());

    [HttpPost]
    public async Task<IActionResult> Start(GameSettingsInputModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(nameof(Index), input);
        }

        if (await games.StartAsync(UserId, input.ToSettings()) is null)
        {
            ModelState.AddModelError("", CannotPlay);
            return View(nameof(Index), input);
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Подтверждённое сервером состояние или итог — для восстановления после сетевой ошибки и таймера.</summary>
    public async Task<IActionResult> State(Guid id) =>
        await games.GetStateAsync(UserId, id) is { } state ? Json(GameStateViewModel.From(state)) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Answer([FromBody] AnswerInputModel? input)
    {
        if (input is null || !ModelState.IsValid)
        {
            return BadRequest();
        }

        return await games.AnswerAsync(UserId, input.ToCommand()) switch
        {
            null => NotFound(),
            { Outcome: AnswerOutcome.InvalidComposition } state => BadRequest(GameStateViewModel.From(state)),
            var state => Json(GameStateViewModel.From(state)),
        };
    }

    private string UserId => users.GetUserId(User)!;
}
