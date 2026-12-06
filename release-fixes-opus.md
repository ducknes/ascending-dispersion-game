# План доработок релиза: игра, статистика, администрирование

Основа: `requirements.md`, `work-plan-opus.md` и решения, согласованные 2026-12-06 (раздел «Согласованные решения»).

## Содержание и статус

Отмечайте `[x]` по мере выполнения. Этапы выполняются по порядку: каждый следующий опирается на предыдущий.

### Порядок работы с Git

Репозиторий: `git@github.com:ducknes/ascending-dispersion-game.git`. PR вливаются только через Squash, поэтому все коммиты этапа превращаются в один коммит в `master`.

**Начало этапа**

1. Рабочая копия чистая, текущая ветка `master` и совпадает с `origin/master`. Если нет, выполнить подготовку из блока «После слияния» ниже.
2. Создать ветку этапа: `git switch -c release/rN-<кратко>`, например `release/r1-game-services`.

**Завершение этапа**

1. `dotnet build AscendingDispersionGame.sln` без ошибок и предупреждений, `dotnet test AscendingDispersionGame.sln` зелёный.
2. Отметить этап `[x]` в этом файле **в той же ветке**. После Squash отдельная отметка в `master` потребовала бы ещё одного PR.
3. `git push -u origin release/rN-<кратко>`, затем `gh pr create --base master` с описанием сделанного.
4. Дождаться зелёного прогона `Tests` в GitHub Actions и передать ссылку на PR владельцу.

**После слияния** (когда владелец написал, что PR влит в `master`)

1. Проверить, что PR действительно влит: `gh pr view <номер> --json state` возвращает `MERGED`. Если нет, остановиться и спросить.
2. Проверить, что рабочая копия чистая (`git status --short`). Если есть незакоммиченные правки, остановиться и спросить.
3. Обновить `master`: `git switch master && git pull --ff-only`. Если `pull` отказал, значит локальный `master` разошёлся с удалённым: остановиться и спросить.
4. Удалить ветку этапа локально: `git branch -D release/rN-<кратко>`. Флаг `-D` нужен потому, что после Squash Git не считает ветку влитой. Коммиты ветки остаются в `git reflog`.
5. Удалить ветку этапа на GitHub, если она ещё есть: `git push origin --delete release/rN-<кратко>`. Её можно восстановить кнопкой «Restore branch» в PR.
6. Обновить индекс CodeGraph: `codegraph sync`.
7. Сообщить владельцу, что репозиторий готов к следующему этапу и какой этап следующий по списку.

- [x] [R0. Git и исходная точка](#r0-git-и-исходная-точка)
- [x] [R1. Разбиение игровых сервисов (без изменения поведения)](#r1-разбиение-игровых-сервисов)
- [x] [R2. Уровни сложности и настройки игры](#r2-уровни-сложности-и-настройки-игры)
- [x] [R3. Генератор наборов и «близкие числа»](#r3-генератор-наборов-и-близкие-числа)
- [x] [R4. Правила: штраф, бонус, очки](#r4-правила-штраф-бонус-очки)
- [x] [R5. Модель игры в БД и пересоздание базы](#r5-модель-игры-в-бд-и-пересоздание-базы)
- [x] [R6. GameService на новых настройках](#r6-gameservice-на-новых-настройках)
- [x] [R7. Интерфейс игры](#r7-интерфейс-игры)
- [x] [R8. Бан на странице игры](#r8-бан-на-странице-игры)
- [x] [R9. Статистика: уровень, очки, фильтры](#r9-статистика-уровень-очки-фильтры)
- [ ] [R10. Рейтинг по уровням](#r10-рейтинг-по-уровням)
- [ ] [R11. Администрирование: все поля, роли, страницы списка](#r11-администрирование-все-поля-роли-страницы-списка)
- [ ] [R12. Остальные сервисы: интерфейсы, отвязка от ViewModels, общее создание пользователя](#r12-остальные-сервисы)
- [ ] [R13. Тесты](#r13-тесты)
- [ ] [R14. README](#r14-readme)
- [ ] [R15. Итоговая проверка](#r15-итоговая-проверка)

Связь с `work-plan-opus.md`: Д1, Д1а → R2–R7, R9, R10; Д2, Д3, Д4, Д5а → R1, R12; Д5 → R12; Д6 → R11; Д7 → R8; Д8 исключён (CRUD новостей достаточно); Д9 → R11; Д10 → R0; Д11 → R14.

## Согласованные решения

| Тема | Решение |
|---|---|
| Требование «увеличение выбора сложности» | Готовые уровни и новые параметры сложности |
| Уровни | Лёгкий, Средний, Сложный, Эксперт и «Свой» (ручная настройка всех параметров) |
| Где заданы уровни | В коде, константами. Администратор их не правит |
| Новые параметры | До 15 чисел; отрицательные числа (нижняя граница диапазона); времена 15–180 с; штраф за ошибку по уровню; бонус за верный набор; режим «близкие числа» |
| «Близкие числа» | Числа берутся из случайного окна шириной 2 × (кол-во чисел) внутри диапазона |
| Предел бонуса | Оставшееся время после бонуса не больше стартовой длительности уровня |
| Очки | За верный набор: кол-во чисел × множитель уровня. За ошибку: −множитель. Счёт не опускается ниже 0. Считает и хранит сервер |
| Рейтинг | Отдельная таблица на каждый готовый уровень: лучший счёт игрока за одну игру; при равенстве выше тот, кто набрал раньше. «Свой» в рейтинг не входит. Удалённые аккаунты показываются с пометкой |
| Статистика | В истории колонки «Уровень» и «Очки». Фильтры общей статистики: уровень и ник. Фильтры по кол-ву чисел, максимуму и времени убираются |
| Старые игры | БД пересоздаётся с нуля: одна новая миграция `InitialCreate`, удаляются все данные (пользователи, новости, игры) |
| Администратор над обычным пользователем | Правит все поля, которые использует сайт (таблица в R11) |
| Администратор над другим администратором | Только смена роли Admin → User. Над своим аккаунтом в админке действий нет |
| Бан администратора | Запрещён. После понижения до пользователя забанить можно |
| Смена роли User → Admin | Активная игра завершается с причиной «Роль изменена», бан снимается, сыгранные игры остаются в статистике и рейтинге |
| Слой сервисов | Все сервисы получают интерфейсы и перестают использовать классы из `ViewModels` |
| Git | Первый шаг плана |

## Целевая структура классов

Новые и перемещаемые классы. Пространства имён следуют папкам, как сейчас (`ascending_dispersion_game.<Папка>`).

| Слой | Класс | Ответственность |
|---|---|---|
| `Models` | `DifficultyLevel` (enum) | Уровни: `Custom = 0`, `Easy = 1`, `Medium = 2`, `Hard = 3`, `Expert = 4` |
| `Models` | `DifficultyPresets` (static) | Параметры готовых уровней, множитель очков, русские названия |
| `Models` | `GameSettings` (record, переработка) | Полный набор параметров игры с проверкой в конструкторе |
| `Models` | `GameEndReason` (дополнение) | Новое значение `RoleChanged = 4` |
| `Services/Game` | `IGameService`, `GameService` | Старт, ответ, состояние игры |
| `Services/Game` | `IActiveGameCloser`, `ActiveGameCloser` | Завершение активной игры по решению администратора (бан, удаление, смена роли) |
| `Services/Game` | `GameSessionStore` | SQL с блокировками строк `FOR UPDATE` (пользователь, активная игра, игра по id) |
| `Services/Game` | `IPuzzleGenerator`, `PuzzleGenerator` | Генерация набора по настройкам, обычный режим и «близкие числа» |
| `Services/Game` | `GameRules` (static, дополнение) | Проверка расстановки, начисление очков, штраф и бонус. Чистые функции без зависимостей, поэтому остаются статическими |
| `Services/Game` | `GameState`, `AnswerCommand`, `AnswerOutcome`, `PlayAvailability` | Данные, которыми сервис обменивается с контроллером |
| `Services/Statistics` | `IStatisticsService`, `StatisticsService` | Личная и общая статистика, рейтинг |
| `Services/Statistics` | `StatisticsQuery`, `PlayerTotals`, `GameHistoryItem`, `RatingEntry` | Данные статистики |
| `Services/Accounts` | `IAccountService`, `AccountService`, `IUserCreator`, `UserCreator` | Кабинет; общее создание обычного пользователя |
| `Services/Administration` | `IUserAdministrationService`, `UserAdministrationService` | Управление пользователями, смена роли |
| `Services/News` | `INewsService`, `NewsService` | Лента и её изменение |
| `Services/Common` | `PagedList<T>` (перенос из `ViewModels/Statistics`) | Страница результатов, общая для сервисов и представлений |

Правило зависимостей: `Controllers` → `Services` и `ViewModels`; `ViewModels` → `Models` и типы данных из `Services`; `Services` → `Models` и `Data`; `Services` не ссылаются на `ViewModels`. Преобразование данных сервиса во ViewModel — статический метод `From(...)` в классе ViewModel, преобразование формы в команду сервиса — метод `To...()` во InputModel.

---

## R0. Git и исходная точка

Цель: чтобы каждую доработку можно было откатить и показать диффом.

1. В корне проекта: `git init`, ветка `master`.
2. Проверить `.gitignore`: `bin/`, `obj/`, `.idea/`, `.DS_Store`, `.codegraph/`, `.env` и `.env.*` (кроме `.env.example`) уже исключены. Убедиться командой `git status --ignored`, что `.env` не попадает в индекс.
3. Первый коммит текущего состояния: «Исходное состояние до доработок релиза».
4. Каждый этап ниже — отдельный коммит (или ветка `release/<этап>`).

Готово, когда: `git log` показывает исходный коммит, `git status` чистый, `.env` не в репозитории.

## R1. Разбиение игровых сервисов

Цель: подготовить структуру под новые функции, не меняя поведение. Покрывает Д2, Д3, Д4 и Д5а для игры. После этапа все существующие тесты проходят без изменения ожиданий.

### Что сделать

1. **Папка `Services/Game`.** Перенести туда `GameService.cs`, `GameRules.cs`, `PuzzleGenerator.cs`; пространство имён `ascending_dispersion_game.Services.Game`.
2. **`GameSessionStore`** (новый, `Services/Game/GameSessionStore.cs`). Перенести из `GameService` без изменений:
   - `LockUserAsync(string userId)` (сейчас публичный метод `GameService`);
   - `LockActiveSessionAsync(string userId)`;
   - `LockSessionAsync(string userId, Guid sessionId)`.
   Комментарий о порядке блокировок «пользователь → сессия» перенести в XML-комментарий класса. Регистрация: `AddScoped<GameSessionStore>()`. Интерфейс не нужен: это доступ к данным внутри слоя сервисов, наружу он не отдаётся.
3. **`IActiveGameCloser` / `ActiveGameCloser`** (новые). Заменяют публичный `GameService.EndActiveAsync`, который сейчас нужен только `UserAdministrationService`.
   - Сигнатура: `Task EndActiveAsync(string userId, GameEndReason reason)`.
   - Причина передаётся явно: при смене роли (R11) её нельзя вывести из полей пользователя, как сейчас делает `FinishIfOver`.
   - Логика: заблокировать активную игру; если дедлайн прошёл — завершить с `TimeExpired` в момент дедлайна, иначе — с переданной причиной в текущий момент; `SaveChangesAsync`.
   - Вызывается внутри транзакции вызывающего после `GameSessionStore.LockUserAsync`. Это условие записать в XML-комментарий интерфейса.
4. **`UserAdministrationService`**: заменить зависимость `GameService` на `GameSessionStore` и `IActiveGameCloser`. В `ModifyAndEndGameAsync` добавить параметр `GameEndReason reason`: `BanAsync` передаёт `Banned`, `DeleteAsync` — `Deleted`.
5. **`IPuzzleGenerator` / `PuzzleGenerator`**: класс становится нестатическим, получает `Random` через конструктор. Регистрация: `AddSingleton(Random.Shared)` и `AddSingleton<IPuzzleGenerator, PuzzleGenerator>()`. В тестах генератор создаётся с `new Random(seed)` и даёт повторяемые наборы.
6. **`IGameService`**: интерфейс с методами `GetActiveAsync`, `StartAsync`, `GetStateAsync`, `AnswerAsync` (и `GetPlayAvailabilityAsync` из R8). `GameController` зависит от `IGameService`.
7. **Отвязка от ViewModels** (Д4 для игры):
   - `Services/Game/GameState.cs` — `record` с полями текущего `GameStateViewModel`. `AnswerOutcome` переезжает в `Services/Game` рядом с ним.
   - `Services/Game/AnswerCommand.cs` — `record AnswerCommand(Guid SessionId, int ExpectedVersion, IReadOnlyList<int>? Arrangement)`.
   - `ViewModels/Game/GameStateViewModel` остаётся JSON-контрактом для `game.js` (имена свойств не менять) и получает `static GameStateViewModel From(GameState state)`.
   - `AnswerInputModel` получает `AnswerCommand ToCommand()`.
   - `GameController`: `Json(GameStateViewModel.From(state))`, `View("Play", GameStateViewModel.From(state))`.
8. `Program.cs`: обновить регистрации (`IGameService`, `IActiveGameCloser`, `GameSessionStore`, `IPuzzleGenerator`).

### Затрагиваемые файлы

`Services/GameService.cs`, `Services/GameRules.cs`, `Services/PuzzleGenerator.cs` (перенос), `Services/UserAdministrationService.cs`, `Controllers/GameController.cs`, `ViewModels/Game/*`, `Program.cs`, `tests/.../GameRulesTests.cs` (вызов генератора через экземпляр), `Views/Game/_ViewImports.cshtml` (using нового пространства имён, если нужно).

Готово, когда: сборка без предупреждений, все 98 тестов проходят (с запущенным Docker), `GameService` не содержит публичных методов, кроме методов `IGameService`.

## R2. Уровни сложности и настройки игры

### Параметры уровней

| Уровень | Чисел | Диапазон | Время | Штраф за ошибку | Бонус за верный набор | Близкие числа | Множитель очков |
|---|---|---|---|---|---|---|---|
| Лёгкий | 4 | 1…20 | 120 с | −2 с | нет | нет | 1 |
| Средний | 6 | 1…50 | 90 с | −5 с | +2 с | нет | 2 |
| Сложный | 9 | −50…100 | 60 с | −7 с | +3 с | нет | 3 |
| Эксперт | 12 | −999…999 | 45 с | −10 с | +3 с | да | 5 |
| Свой | 3–15 | от −999 до 999 | 15, 30, 45, 60, 90, 120, 180 с | 0, 2, 5, 7, 10 с | 0, 1, 2, 3, 5 с | на выбор | 1 |

### Что сделать

1. **`Models/DifficultyLevel.cs`** — enum со значениями из таблицы «Целевая структура». Значения фиксированы явно: они хранятся в БД.
2. **`Models/GameSettings.cs`** — переработать:
   - Свойства: `Level`, `NumberCount`, `MinNumber`, `MaxNumber`, `DurationSeconds`, `PenaltySeconds`, `BonusSeconds`, `CloseNumbers`.
   - Константы границ: `MinNumberCount = 3`, `MaxNumberCount = 15`, `MinRangeValue = -999`, `MaxRangeValue = 999`.
   - Списки: `AllowedDurations = [15, 30, 45, 60, 90, 120, 180]`, `AllowedPenalties = [0, 2, 5, 7, 10]`, `AllowedBonuses = [0, 1, 2, 3, 5]`.
   - Проверки в конструкторе (как сейчас, `ArgumentOutOfRangeException`): кол-во в границах; `MinNumber < MaxNumber`; оба конца в −999…999; `MaxNumber − MinNumber + 1 ≥ NumberCount` (уникальных чисел хватает); длительность, штраф и бонус из списков.
   - Фабрики: `static GameSettings ForLevel(DifficultyLevel level)` для готовых уровней (для `Custom` — исключение) и `static GameSettings Custom(...)`. Публичный конструктор сделать `private`, чтобы уровень и параметры не расходились.
   - `Default` → `ForLevel(DifficultyLevel.Easy)`.
   - Удалить константы `MinMaxNumber`, `MaxMaxNumber`.
3. **`Models/DifficultyPresets.cs`** (static):
   - `IReadOnlyList<DifficultyLevel> Rated` — четыре готовых уровня (порядок вкладок рейтинга и кнопок выбора).
   - `GameSettings Settings(DifficultyLevel level)` — параметры из таблицы.
   - `int ScoreMultiplier(DifficultyLevel level)` — 1/2/3/5, для `Custom` — 1.
   - `string DisplayName(DifficultyLevel level)` — «Лёгкий», «Средний», «Сложный», «Эксперт», «Свой». Используется во всех представлениях вместо `ToString()`.
4. **`ViewModels/Game/GameSettingsInputModel.cs`** — переработать:
   - `DifficultyLevel Level` (по умолчанию `Easy`).
   - `CustomSettingsInputModel? Custom` — вложенная модель с полями «Своего» уровня и атрибутами `[Range]` для клиентской проверки.
   - Реализовать `IValidatableObject`: при `Level == Custom` поле `Custom` обязательно, длительность, штраф и бонус проверяются по спискам `GameSettings` (это убирает текущее дублирование списка в `[AllowedValues(30, 60, 120)]`), `MinNumber < MaxNumber`, хватает уникальных чисел.
   - `GameSettings ToSettings()` — `ForLevel` или `Custom`.
   - Почему вложенная модель: поля «Своего» лежат в `<fieldset disabled>`, пока выбран готовый уровень. Браузер не отправляет отключённые поля, jQuery Validation их не проверяет, и сервер не показывает ошибок по скрытым полям.

### Затрагиваемые файлы

`Models/GameSettings.cs`, новые `Models/DifficultyLevel.cs`, `Models/DifficultyPresets.cs`, `ViewModels/Game/GameSettingsInputModel.cs`, новый `ViewModels/Game/CustomSettingsInputModel.cs`.

## R3. Генератор наборов и «близкие числа»

### Что сделать (`Services/Game/PuzzleGenerator.cs`)

1. Диапазон — `MinNumber…MaxNumber` вместо `1…MaxNumber`.
2. Обычный режим: перемешать весь диапазон и взять первые `NumberCount` (как сейчас). Диапазон не больше 1999 чисел, это дёшево. Обновить комментарий `shortcut:` под новый размер.
3. Режим «близкие числа» (`CloseNumbers = true`):
   - ширина окна `w = min(2 × NumberCount, MaxNumber − MinNumber + 1)`;
   - начало окна — случайное число от `MinNumber` до `MaxNumber − w + 1` включительно;
   - из окна выбрать `NumberCount` уникальных чисел тем же перемешиванием.
4. Защита от уже упорядоченного набора (обмен первых двух) остаётся для обоих режимов.

## R4. Правила: штраф, бонус, очки

### Что сделать (`Services/Game/GameRules.cs`)

1. Удалить константу `MistakePenalty = 5 с`: штраф берётся из `GameSettings.PenaltySeconds`.
2. Добавить чистые функции:
   - `int PointsForCorrect(GameSettings s)` = `s.NumberCount × DifficultyPresets.ScoreMultiplier(s.Level)`;
   - `int ApplyMistake(int score, GameSettings s)` = `Math.Max(0, score − ScoreMultiplier(s.Level))`;
   - `DateTimeOffset ApplyBonus(DateTimeOffset deadline, DateTimeOffset now, GameSettings s)` = `min(deadline + BonusSeconds, now + DurationSeconds)`;
   - `DateTimeOffset ApplyPenalty(DateTimeOffset deadline, GameSettings s)` = `deadline − PenaltySeconds`.
3. Обоснование статического класса записать в XML-комментарий: функции детерминированы и не имеют зависимостей, подменять их в тестах не нужно.

## R5. Модель игры в БД и пересоздание базы

> **Внимание: уничтожает все данные.** Этап удаляет пользователей, новости и игры. Администратор создаётся заново из `ADMIN_*` при первом запуске. Команды сброса выполняет владелец проекта вручную.

### Что сделать

1. **`Models/GameSession.cs`**: добавить `Level` (`DifficultyLevel`), `MinNumber`, `PenaltySeconds`, `BonusSeconds`, `CloseNumbers` (`bool`), `Score` (`int`). Добавить метод `GameSettings ToSettings()`: сейчас `GameService.AnswerAsync` собирает настройки из полей сессии вручную, после изменения это делается в одном месте.
2. **`Models/GameSession.cs`, `GameEndReason`**: добавить `RoleChanged = 4`.
3. **`Data/ApplicationDbContext.cs`**: индекс для рейтинга `HasIndex(s => new { s.Level, s.Score })`. Частичный уникальный индекс активной игры не менять.
4. **Миграции**: удалить `Data/Migrations/20261017133443_InitialCreate.cs`, `.Designer.cs` и `ApplicationDbContextModelSnapshot.cs`, создать новую:
   ```sh
   dotnet tool restore
   ConnectionStrings__DefaultConnection="Host=localhost;Database=design_time" \
     dotnet ef migrations add InitialCreate -o Data/Migrations
   ```
5. **Сброс БД** (выполняет владелец):
   - Docker Compose: `docker compose down -v`, затем `docker compose up --build -d`.
   - Локальная PostgreSQL: `dotnet ef database drop`, затем запуск сайта.
   Интеграционные тесты поднимают чистую БД сами, их это не касается.

## R6. GameService на новых настройках

### Что сделать (`Services/Game/GameService.cs`)

1. `StartAsync`: сохранять в сессию все поля `GameSettings`; генерировать набор через `IPuzzleGenerator`.
2. `AnswerAsync`:
   - `Correct`: `SolvedCount++`, `Score += PointsForCorrect`, `Deadline = ApplyBonus(...)`, новый набор, `Version++`.
   - `WrongOrder`: `MistakeCount++`, `Score = ApplyMistake(...)`, `Deadline = ApplyPenalty(...)`, `Version++`; завершение игры, если время исчерпано (как сейчас).
   - Настройки — через `session.ToSettings()`.
3. `GameState`: добавить `Level`, `LevelName`, `MinNumber`, `PenaltySeconds`, `BonusSeconds`, `CloseNumbers`, `Score`. Те же поля добавить в `GameStateViewModel` (JSON для `game.js`).

## R7. Интерфейс игры

### `Views/Game/Index.cshtml` (форма старта)

1. Выбор уровня — карточки Bootstrap (`row row-cols-1 row-cols-md-5 g-2`), каждая — `input type="radio" class="btn-check"` с `label class="btn btn-outline-primary"`. В карточке: название уровня и параметры из `DifficultyPresets` (чисел, диапазон, время, штраф, бонус, «близкие числа», множитель).
2. «Свой» — пятая карточка. Под карточками `<fieldset id="custom-settings" disabled>` с полями: кол-во (number 3–15), минимум и максимум (number −999…999), время/штраф/бонус (`select` из списков `GameSettings`), «Близкие числа» (`form-check form-switch`). Атрибут `disabled` выставляет сервер, если выбран не «Свой».
3. Небольшой скрипт в `@section Scripts`: при смене радиокнопки включает или отключает `fieldset` (класс `d-none` для скрытия).
4. Текст правил под формой: штраф и бонус зависят от уровня; «Свой» не входит в рейтинг.

### `Views/Game/Play.cshtml`

1. Подзаголовок: «Уровень: {название}. Чисел: N, диапазон Min…Max, время T с, ошибка −P с, верный набор +B с».
2. В счётчики `game-counters` добавить «Очки» (`id="game-score"`).

### `wwwroot/js/game.js`

1. `applyState`: обновлять `game-score`.
2. `handleAnswer`: сообщение об ошибке собирается из `state.penaltySeconds` и множителя вместо текста «−5 секунд»; сообщение о верном ответе показывает `+очки` и `+бонус с`, если бонус больше 0.
3. `endReasons`: добавить `RoleChanged: 'Игра завершена: роль аккаунта изменена.'`.
4. `showResult`: добавить очки в итог.
5. Отрицательные числа: селектор `[data-value="${focusValue}"]` уже в кавычках и работает с минусом; проверить вручную.

### `wwwroot/css/game.css`

1. Ряд до 15 чисел: проверить перенос строк (`flex-wrap` уже есть) на ширине 375 px и 1280 px.
2. Числа вида «−999»: заменить `width: 4rem` на `min-width: 4rem` с `padding-inline: 0.5rem`, чтобы четыре знака не обрезались.

## R8. Бан на странице игры

Сейчас забаненный видит форму и узнаёт о бане только после «Начать».

1. `IGameService.GetPlayAvailabilityAsync(string userId)` → `PlayAvailability(bool CanPlay, DateTimeOffset? BannedUntil, string? BanReason)`.
2. Новая `ViewModels/Game/GameIndexViewModel`: `GameSettingsInputModel Settings` и `PlayAvailability Availability`. `GameController.Index` и ветки ошибок в `Start` отдают её.
3. `Views/Game/Index.cshtml`: при `!CanPlay` — `alert alert-warning` с причиной и сроком бана и ссылкой на статистику; кнопка «Начать» с `disabled`.
4. Проверка в `GameService.StartAsync` под блокировкой остаётся: страница могла открыться до бана.

## R9. Статистика: уровень, очки, фильтры

1. **`StatisticsQuery`** (вместо `StatisticsFilter`, `Services/Statistics`): `Player`, `DifficultyLevel? Level`. Поля `NumberCount`, `MaxNumber`, `DurationSeconds` удалить. Для привязки строки запроса контроллер использует `ViewModels/Statistics/StatisticsFilterInputModel` с теми же двумя полями и методом `ToQuery()`.
2. **`StatisticsService.GetGeneralAsync`**: фильтр по `Level`; фильтры по параметрам удалить.
3. **`GameHistoryItem`**: добавить `Level`, `MinNumber`, `Score`. `PlayerTotals`: добавить `Score` (сумма очков).
4. **Личная статистика** (`GetPersonalAsync`): добавить сумму очков.
5. **`Views/Statistics/Index.cshtml`**: форма фильтров — ник и `select` уровня («Любой» + пять уровней). Ссылки игроков и `_Pager` передают `player` и `level`.
6. **`Views/Statistics/_History.cshtml`**: колонки «Уровень», «Диапазон» как `Min…Max`, «Очки»; в `ReasonText` добавить `RoleChanged => "Роль изменена"`.
7. **`Views/Statistics/My.cshtml`**: строка «Очков всего».
8. **`_Pager.cshtml`** перенести в `Views/Shared`: он нужен ещё рейтингу и списку пользователей (R10, R11).

## R10. Рейтинг по уровням

1. **`IStatisticsService.GetRatingAsync(DifficultyLevel level, int page)`** → `PagedList<RatingEntry>`.
   - `RatingEntry`: `Place`, `Nickname`, `IsAccountDeleted`, `BestScore`, `AchievedAt`, `Games` (кол-во игр на уровне).
   - Источник — `Completed()` (завершённые и истёкшие игры), отбор `Level == level`.
   - Группировка по игроку: `BestScore = Max(Score)`, `AchievedAt` — самое раннее время окончания игры с лучшим счётом (`FinishedAt ?? Deadline`).
   - Порядок: `BestScore` по убыванию, `AchievedAt` по возрастанию, затем `NormalizedUserName`.
   - Место = `(page − 1) × PageSize + номер в странице`.
   - `level == Custom` → пустой результат (контроллер не даёт его выбрать).
   - Проверить в тесте, что Npgsql переводит запрос в один SQL. Если нет — переписать на `FromSql` с оконной функцией `ROW_NUMBER() OVER (PARTITION BY "UserId" ORDER BY "Score" DESC, ...)`.
2. **`StatisticsController.Rating(DifficultyLevel level = Easy, int page = 1)`**: доступ как у общей статистики (`[Authorize]`, бан не мешает); `Custom` → перенаправление на `Easy`.
3. **`Views/Statistics/Rating.cshtml`**: вкладки Bootstrap `nav nav-tabs` из `DifficultyPresets.Rated` (обычные ссылки `?level=...`, без JavaScript); таблица «Место, Игрок, Лучший счёт, Когда, Игр»; метка «аккаунт удалён» как в общей статистике; `_Pager`.
4. **`Views/Shared/_Layout.cshtml`**: пункт меню «Рейтинг» для вошедших, рядом со «Статистикой».

## R11. Администрирование: все поля, роли, страницы списка

### Поля обычного пользователя

| Поле | Как правится | Состояние |
|---|---|---|
| Ник (`UserName`) | Форма «Изменить» | Есть |
| Email | Форма «Изменить» | Есть |
| Email подтверждён (`EmailConfirmed`) | Флажок в форме «Изменить» | Добавить. Сейчас сайт подтверждения не требует, поле справочное |
| Пароль | Страница «Пароль» | Есть |
| Бан: флаг, срок, причина | Страница «Забанить» | Есть. Добавить: если бан уже действует, форма открывается с текущими сроком и причиной, и их можно изменить |
| Скрытие (`DeletedAt`) | «Скрыть» / «Восстановить» | Есть |
| Защитная блокировка входа (`LockoutEnd`, `AccessFailedCount`) | Кнопка «Снять блокировку входа», видна, пока блокировка действует | Добавить |
| Роль | Кнопка «Сделать администратором» | Добавить |
| Телефон, 2FA, служебные поля (`SecurityStamp`, `ConcurrencyStamp`, `PasswordHash`, `Normalized*`, `LockoutEnabled`) | Не правятся | Сайт телефон и 2FA не использует; служебные поля ведёт Identity; `LockoutEnabled` должен оставаться включённым для защиты от перебора паролей |

### Смена роли

1. `IUserAdministrationService.ChangeRoleAsync(string actorId, string targetId, string newRole)`:
   - `actorId == targetId` → отказ (над своим аккаунтом действий нет; заодно в системе всегда остаётся хотя бы один администратор — тот, кто действует);
   - скрытый аккаунт → отказ с сообщением «Сначала восстановите аккаунт»;
   - транзакция: `GameSessionStore.LockUserAsync` → `RemoveFromRoleAsync` / `AddToRoleAsync`;
   - User → Admin: снять бан (поля бана в `null`), `IActiveGameCloser.EndActiveAsync(id, RoleChanged)`;
   - Admin → User: только смена роли.
2. Обновление прав в открытой сессии: `SecurityStampValidatorOptions.ValidationInterval = TimeSpan.Zero` (`Program.cs`) пересобирает cookie-принципала на каждом запросе, поэтому новые роли должны применяться сразу. Проверить интеграционным тестом: повышенный пользователь получает 403 на `/Game` следующим же запросом. Если тест не проходит — вызвать `UpdateSecurityStampAsync` (пользователь будет разлогинен).
3. Администраторы по-прежнему недоступны для правки, пароля, бана и скрытия: `FindManagedAsync` не меняется. Для смены роли — отдельный поиск `FindForRoleChangeAsync`, который пропускает администраторов, кроме себя.

### Список пользователей (Д9)

1. `ListAsync(string? search, int page)` → `PagedList<UserSummary>`: запрос к `db.Users` с ролью (join `UserRoles`/`Roles`), поиск по нормализованному нику или email (`Contains`), сортировка по нику, `PageSize = 20`. Убрать комментарий `shortcut:` о загрузке всего списка.
2. В список попадают и администраторы (колонка «Роль»). У администратора — только кнопка «Сделать пользователем», у себя — никаких кнопок.
3. `Views/AdminUsers/Index.cshtml`: форма поиска (GET), колонка «Роль», колонка состояния с блокировкой входа, `_Pager`.

### Затрагиваемые файлы

`Controllers/AdminUsersController.cs` (actions `ChangeRole`, `Unlock`, передача `actorId` из `UserManager.GetUserId(User)`), `Services/UserAdministrationService.cs`, `ViewModels/AdminUsers/*` (новая `AdminEditUserViewModel` с `EmailConfirmed` вместо общей `EditProfileViewModel`), `Views/AdminUsers/Index.cshtml`, `Edit.cshtml`, `Ban.cshtml`.

## R12. Остальные сервисы

Покрывает Д2, Д4 и Д5 для кабинета, администрирования, новостей и статистики.

1. **Интерфейсы** (Д2): `IAccountService`, `IUserAdministrationService`, `INewsService`, `IStatisticsService`. Контроллеры зависят от интерфейсов; регистрации в `Program.cs` — `AddScoped<IX, X>()`.
2. **Папки**: `Services/Accounts`, `Services/Administration`, `Services/News`, `Services/Statistics`; `RussianIdentityErrorDescriber` — в `Services/Accounts`.
3. **Отвязка от ViewModels** (Д4). Типы данных сервисов (`record`):
   - кабинет: `RegisterCommand(Nickname, Email, Password)`, `LoginCommand`, `ProfileData(Nickname, Email)`, `AccountDetails`, `PasswordChange`;
   - администрирование: `UserSummary`, `AdminUserUpdate`, `BanCommand`, `PasswordReset`;
   - новости: `NewsPostData(Title, Body)`, `NewsItem`, `NewsPage` (или `PagedList<NewsItem>`);
   - статистика: из R9 и R10.
   ViewModels получают `From(...)`, InputModels — `To...()`. Атрибуты валидации остаются на InputModels; бизнес-проверки (срок бана в будущем и т. п.) — в сервисах.
4. **Общее создание пользователя** (Д5): `IUserCreator.CreateRegularAsync(string nickname, string email, string password)` — транзакция «создать + роль User», которая сейчас повторяется в `AccountService.RegisterAsync` и `UserAdministrationService.CreateAsync`. Оба сервиса вызывают его; вход после регистрации остаётся в `AccountService`.
5. **`PagedList<T>`** перенести в `Services/Common`; `ToPageAsync` (сейчас в `StatisticsService`) вынести туда же как метод расширения `IQueryable<T>.ToPageAsync(page, pageSize)` и использовать в новостях, статистике, рейтинге и списке пользователей.

Готово, когда: `grep -r "ViewModels" Services/` ничего не находит; все контроллеры принимают в конструкторе только интерфейсы и `UserManager`.

## R13. Тесты

Тесты обновляются вместе с каждым этапом; здесь полный список изменений. Интеграционные тесты требуют запущенный Docker (Testcontainers, `postgres:17-alpine`).

### Изменить существующие

| Файл | Что изменить |
|---|---|
| `GameRulesTests.cs` | `Settings_AcceptBoundaries` и `Settings_RejectOutOfRange` — новые границы (кол-во 3–15, −999…999, новые списки времени, штрафа, бонуса). Кейсы с 45 и 180 с теперь допустимы. `SettingsForm_Defaults...` — по умолчанию «Лёгкий». Генератор через экземпляр с `new Random(seed)` |
| `GameTests.cs` | Форма старта: поля `Level` и `Custom.*` вместо `NumberCount`/`MaxNumber`/`DurationSeconds` (метод в строках ~355–360). Штраф — по уровню вместо 5 с (`PenaltyExhaustingTime_EndsGameAtOnce`, `FullCycle_OnManagedTime`) |
| `StatisticsTests.cs` | Фильтр по уровню вместо параметров; ссылки пейджера с `level` (`PagerLinks_KeepFilters`); колонки «Уровень» и «Очки» |
| `AdminUsersTests.cs` | `Actions_OnAdminAccount_AreNotFound` — оставить для правки, бана, пароля, скрытия; список теперь содержит администраторов |

### Добавить

| Где | Тест |
|---|---|
| `GameRulesTests.cs` | Каждый готовый уровень: `ForLevel` даёт параметры из таблицы R2 |
| `GameRulesTests.cs` | `Custom`: отказ при `Min ≥ Max`, при нехватке уникальных чисел, при значениях вне списков |
| `GameRulesTests.cs` | Генератор: числа в `Min…Max`, включая отрицательные; уникальны; не упорядочены |
| `GameRulesTests.cs` | «Близкие числа»: размах набора `max − min < 2 × NumberCount` |
| `GameRulesTests.cs` | Очки: начисление по множителю; ошибка не опускает счёт ниже 0 |
| `GameRulesTests.cs` | Бонус: дедлайн не дальше `now + DurationSeconds` |
| `GameTests.cs` | Верный ответ на «Среднем»: +12 очков и +2 с к дедлайну; ошибка: −2 очка и −5 с |
| `GameTests.cs` | Старт «Своего» с невалидными параметрами: форма с ошибкой, игра не создана |
| `GameTests.cs` | Забаненный видит предупреждение и неактивную кнопку на `/Game` |
| `StatisticsTests.cs` | Рейтинг: порядок по лучшему счёту; при равенстве раньше набравший выше; «Свой» не попадает; удалённый — с пометкой; доступ гостю закрыт, забаненному открыт |
| `AdminUsersTests.cs` | User → Admin: активная игра завершена с `RoleChanged`, бан снят, следующий запрос к `/Game` — 403, игры остались в статистике |
| `AdminUsersTests.cs` | Admin → User: может начать игру |
| `AdminUsersTests.cs` | Смена своей роли и роли скрытого аккаунта отклоняется |
| `AdminUsersTests.cs` | Снятие блокировки входа; изменение `EmailConfirmed`; изменение срока и причины действующего бана |
| `AdminUsersTests.cs` | Поиск и страницы в списке пользователей |
| `AccountTests.cs` | Регистрация и создание админом идут через общий `IUserCreator`: роль User назначена в обоих случаях (существующие тесты должны пройти без изменений) |

## R14. README

1. «Правила игры»: таблица уровней из R2, «Свой», штраф и бонус по уровню, предел бонуса, формула очков.
2. Новый раздел «Рейтинг»: правила таблиц по уровням.
3. «Бан и удаление»: строка «Смена роли» и правило «администратора нельзя забанить».
4. «Миграции»: предупреждение, что релиз пересоздаёт БД (`docker compose down -v`).
5. Новый раздел «Архитектура»: слои, правило зависимостей, таблица классов из «Целевой структуры» — для работы в следующем семестре.

## R15. Итоговая проверка

1. `dotnet build AscendingDispersionGame.sln` — без ошибок и предупреждений.
2. `dotnet test AscendingDispersionGame.sln` с запущенным Docker — все тесты зелёные.
3. Сброс БД по R5 и `docker compose up --build -d`.
4. Ручная проверка в браузере:
   - игрок: каждый уровень и «Свой», отрицательные числа, «близкие числа» на «Эксперте», бонус и штраф, итог с очками;
   - бан: предупреждение на `/Game`, статистика и рейтинг доступны;
   - админ: правка всех полей, снятие блокировки входа, смена роли в обе стороны, поиск и страницы списка;
   - рейтинг: вкладки, места, пометка удалённых;
   - ширина 375 px и 1280 px.
5. Отметить этапы в содержании этого файла.
