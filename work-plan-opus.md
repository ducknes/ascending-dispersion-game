# План доработок по требованиям (`requirements.md`)

Проверено 2026-12-06: код, представления, README, сборка (`dotnet build` без ошибок и предупреждений), тесты (`dotnet test`: 25 модульных прошли, 73 интеграционных не запустились, потому что не был запущен Docker для Testcontainers).

## Соответствие требованиям

| # | Требование | Статус | Где реализовано |
|---|---|---|---|
| 1 | C#, ASP.NET Core | Выполнено | .NET 10, `ascending-dispersion-game.csproj` |
| 2 | PostgreSQL | Выполнено | Npgsql + EF Core, миграции в `Data/Migrations`, `compose.yaml` |
| 3 | MVC | Выполнено | `Controllers/`, `Views/`, `ViewModels/`, `Models/` |
| 4 | Чистый код, слои, SOLID, комментарии | Частично | XML-комментарии есть везде. Замечания по SOLID и слоям — в таблице доработок (Д2–Д5) |
| 5 | Регистрация, роли «админ» и «пользователь» | Выполнено | `AccountController`, `Models/Roles.cs`, `DatabaseInitializer` |
| 6 | Админ не играет | Выполнено | `[Authorize(Roles = Roles.User)]` на `GameController`, пункт «Игра» скрыт в меню |
| 7 | Админ: добавлять, удалять, банить пользователей | Выполнено | `AdminUsersController`: Create, Delete (мягкое), Restore, Ban, Unban |
| 8 | Админ: редактировать все поля любого пользователя | Частично | Редактируются ник, email, пароль, бан. Нет полей `EmailConfirmed`, `LockoutEnd` (снятие защитной блокировки входа), роль. Другие администраторы недоступны для управления (Д6) |
| 9 | Админ: настройка новостной ленты | Выполнено (базово) | `AdminNewsController`: создать, изменить, удалить. Настроек самой ленты нет (Д8) |
| 10 | Пользователь: новостная лента | Выполнено | `HomeController` + `NewsService`, постранично |
| 11 | Пользователь: кабинет | Выполнено | `Account/Index`, `Edit`, `ChangePassword` |
| 12 | Пользователь: игра | Выполнено | `GameController`, `GameService`, `wwwroot/js/game.js`; соответствует варианту 1 из `IMG_4625.JPG` |
| 13 | Статистика: своя и по всем пользователям | Выполнено | `Statistics/My`, `Statistics/Index` с фильтрами |
| 14 | При бане можно войти и смотреть статистику, но не играть | Выполнено | `GameService.StartAsync`/`FinishIfOver`, бан завершает текущую игру |
| 15 | Фронт на Bootstrap | Выполнено | Bootstrap 5.3 в `wwwroot/lib`, `_Layout.cshtml` |
| 16 | Увеличение выбора сложности, выбор уровня сложности | **Не выполнено** | Сейчас только три ручных параметра (кол-во чисел 3–10, максимум 10–999, время 30/60/120). Уровней сложности нет (Д1) |

## Таблица доработок

Приоритет: **Высокий** — прямое требование не выполнено; **Средний** — требование выполнено частично или замечание по критерию «чистый код / SOLID»; **Низкий** — улучшение для работы в следующем семестре.

| ID | Приоритет | Доработка | Что сделать | Затрагиваемые файлы |
|---|---|---|---|---|
| Д1 | Высокий | Уровни сложности | Ввести `enum DifficultyLevel` (например, Лёгкий / Средний / Сложный / Эксперт / Свой) и пресеты параметров в `GameSettings` (например, 4 числа до 20 за 120 с; 6 до 50 за 60 с; 8 до 200 за 60 с; 10 до 999 за 30 с). Форма старта: выбор уровня через Bootstrap `btn-group`/`select`, ручные поля только для «Свой». Сохранять уровень в `GameSession` (новая колонка + миграция), показывать в истории и добавить фильтр по уровню в общей статистике | `Models/GameSettings.cs`, `Models/GameSession.cs`, `ViewModels/Game/GameSettingsInputModel.cs`, `Views/Game/Index.cshtml`, `Services/GameService.cs`, `Services/StatisticsService.cs`, `ViewModels/Statistics/*`, `Views/Statistics/*`, новая миграция, тесты |
| Д1а | Высокий | Расширение выбора сложности | Добавить параметры, которых сейчас нет: больше вариантов времени (например, 15/30/45/60/90/120/180), числа до 15 штук, отрицательные числа (диапазон от −N до N), штраф за ошибку, зависящий от уровня. Сделать генерацию набора стратегией по уровню (см. Д3) | `Models/GameSettings.cs`, `Services/PuzzleGenerator.cs`, `Services/GameRules.cs`, `GameSettingsInputModel` (атрибут `AllowedValues` сейчас дублирует `AllowedDurations`), `README.md` |
| Д2 | Средний | Интерфейсы сервисов (DIP) | Контроллеры зависят от конкретных классов. Выделить `IAccountService`, `IUserAdministrationService`, `INewsService`, `IGameService`, `IStatisticsService`, регистрировать по интерфейсу в `Program.cs` | `Services/*`, `Controllers/*`, `Program.cs` |
| Д3 | Средний | Генератор и правила как внедряемые зависимости | `PuzzleGenerator` и `GameRules` статические, `Random.Shared` нельзя подменить в тестах. Сделать `IPuzzleGenerator` (стратегия на уровень сложности) и внедрять через DI | `Services/PuzzleGenerator.cs`, `Services/GameRules.cs`, `Services/GameService.cs`, `Program.cs` |
| Д4 | Средний | Сервисы не должны зависеть от ViewModels | Сервисы принимают и возвращают классы из `ViewModels` (`RegisterViewModel`, `GameStateViewModel` и др.), то есть бизнес-слой знает о представлении. Ввести DTO/команды в слое сервисов, маппинг во ViewModel — в контроллерах | `Services/*`, `Controllers/*`, `ViewModels/*` |
| Д5 | Средний | Дублирование создания пользователя | Одинаковый код «создать + роль User в транзакции» в `AccountService.RegisterAsync` и `UserAdministrationService.CreateAsync`. Вынести в один метод | `Services/AccountService.cs`, `Services/UserAdministrationService.cs` |
| Д5а | Средний | Разделение `GameService` | `GameService.LockUserAsync`/`EndActiveAsync` публичны только ради `UserAdministrationService`. Вынести блокировки в отдельный класс (например, `UserLock`) или интерфейс для завершения игр | `Services/GameService.cs`, `Services/UserAdministrationService.cs` |
| Д6 | Средний | «Редактировать все поля любого пользователя» | Уточнить у преподавателя, входят ли администраторы в «любого пользователя». Добавить в форму админа: подтверждение email, снятие защитной блокировки входа (`LockoutEnd`), смену роли; поля бана сделать редактируемыми прямо на странице редактирования | `Controllers/AdminUsersController.cs`, `Services/UserAdministrationService.cs`, `ViewModels/AdminUsers/*`, `Views/AdminUsers/Edit.cshtml` |
| Д7 | Средний | Показ бана на странице игры | Сейчас забаненный видит форму старта и получает ошибку только после «Начать». Показывать предупреждение и неактивную кнопку сразу | `Controllers/GameController.cs`, `Views/Game/Index.cshtml` |
| Д8 | Низкий | Настройка новостной ленты | Если «настройка» значит больше, чем CRUD: закрепление новости, черновик/скрытие, размер страницы ленты в настройках (сейчас константа `NewsService.PageSize = 10`) | `Models/NewsPost.cs`, `Services/NewsService.cs`, `Views/AdminNews/*`, миграция |
| Д9 | Низкий | Постраничный список пользователей | `UserAdministrationService.ListAsync` грузит всех в память (помечено `shortcut:`). Добавить страницы и поиск по нику/email | `Services/UserAdministrationService.cs`, `Views/AdminUsers/Index.cshtml` |
| Д10 | Низкий | Репозиторий Git | Папка не является Git-репозиторием. Для передачи проекта на следующий семестр инициализировать Git, проверить, что `.env` не попадёт в коммит (он в `.gitignore`), убрать `.DS_Store` и `.idea/` | корень проекта, `.gitignore` |
| Д11 | Низкий | Документация | После Д1 обновить раздел «Правила игры» в `README.md`; добавить краткое описание архитектуры (слои и зависимости) для следующего семестра | `README.md` |

## Рекомендуемый порядок

1. Д1 + Д1а + Д3 вместе: уровни сложности и генератор-стратегия меняют одни и те же файлы.
2. Д7, Д6 — небольшие правки по прямым требованиям.
3. Д2, Д4, Д5, Д5а — рефакторинг под критерий SOLID, после него прогнать все тесты с запущенным Docker.
4. Д8–Д11 — по необходимости.
