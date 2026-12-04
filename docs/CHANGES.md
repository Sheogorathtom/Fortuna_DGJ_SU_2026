# CHANGES: текущий проект → GDD.md

Сравнение того, что уже есть в ветке `feature/tactics-core` (этапы 1–7 по старому диздоку), с новым `GDD.md`.
Пути ниже — относительно `Assets/_Project/`.

## 1. Уже соответствует GDD (оставляем)

| Что | Где | Комментарий |
|---|---|---|
| Доска 9×5, `GridPos`, генералы в среднем ряду крайних колонок | `Core/Model/Board.cs`, `GridPos.cs`, `GameRules.cs` | без изменений |
| Мана 2/3, +1 за свой ход, максимум 6, остаток не копится | `Core/Turns/ManaRefillHook.cs`, `GameRules` | первый игрок станет параметром раунда |
| Движение: генерал 3, остальные 2, диагональ 2, сквозь своих да / врагов нет, после атаки не ходить | `Core/Rules/MovementRules.cs`, `MoveCommand.cs` | без изменений |
| Атака по 8 соседям, ответ, одновременный урон, смерть при 0 HP, победа по генералу, ничья | `AttackCommand.cs`, `DamageRules.cs`, `StateChecks.cs` | ничья станет «переигровкой раунда» на уровне матча |
| Призыв вокруг своего генерала/юнита, призванный действует со следующего хода | `SummonRules.cs`, `Unit.IsSummoningSick` | добавить исключение для миньонов мага |
| Лечение не выше максимума | `HealRules.cs` | без изменений |
| Командная архитектура, события, глубокий `Clone`, `GameRandom` с зерном | `Core/Engine/*`, `Commands/*`, `Events/*` | основа для аукциона и матча |
| `LegalActions`, `TurnInteraction` (клики → команды), жадный бот | `Core/Engine/LegalActions.cs`, `Core/Interaction/*`, `AI/*` | расширить под формы/цели способностей |
| View: доска, юниты с анимациями, очередь событий, HUD, рука, подсказки, экран конца | `Game/*` | переиспользуем в бою |
| Модель рыцаря для игрока | `VisualConfig.asset` | для всех юнитов игрока |

## 2. Изменить

| Что | Было | Станет (GDD) | Файлы |
|---|---|---|---|
| Рука в бою | 5 карт из колоды + добор | 7 карт из аукциона, все доступны сразу, каждая один раз | `GameEngine.StartMatch`, `PlayerState`, `GameRules` |
| Первый ход | всегда бот (`FirstPlayer = Right`) | задаётся матчем: раунд 1 игрок, 2 бот, 3 игрок | `GameRules`/параметры раунда, `GameEngine` |
| Хилер | 2 маны, цель по желанию, любой юнит | 4 маны, цель **обязательна**, только свой юнит/генерал | `TargetRequirement` (+ фильтр «свои»), данные карты |
| Цели и эффекты карт | `TargetRequirement` + эффекты на юнита или «всем» | `IAreaShape` (точка, горизонталь, вертикаль, диагональ на выбор, 3×3, всё поле) + `IEffect` по клеткам области | `Core/Effects/*`, новое `Core/Shapes/*`, `PlayCardCommand`, `TargetingRules`, `LegalActions`, `TurnInteraction` |
| Команда розыгрыша | `PlayCard(card, placement, targetUnit)` | `PlayCard(card, клетка призыва?, клетка цели?, вариант формы)` | `PlayCardCommand.cs` |
| Карточный POCO ✅ | `Core.Cards.CardDefinition` | переименован в `CardData`, имя `CardDefinition` занял ассет из GDD | `Core/Cards/*`, всё, что ссылается |
| Конфиги в Inspector ✅ | `RulesAsset`, `CardAsset` | `MatchConfig` (мана, монеты, лимит карт, режим аукциона), `CardDefinition` (цена, атака, HP, эффект, форма), пул способностей | `Game/Data/*`, `Data/*.asset` |
| Бой ↔ матч ✅ | один бой, «Заново» перезагружает сцену | бой — часть раунда; итог боя уходит в `MatchState` | `BattleController`, `GameOverPanel` |
| Модели бота | орк / зомби / пришелец | скелеты (нет в ассетах — см. §5) | `VisualConfig.asset` |
| Рука соперника ✅ | скрыта (только счётчик) | карты соперника видны | `HandView`, `BattleHud` |
| Бот в бою | без способностей с формами | выбирает клетку и вариант формы, учитывает стан | `AI/GreedyBot.cs`, `PositionEvaluator.cs` |
| Камера боя | 45° | по ответу на вопрос §6 | `BoardCameraRig` |
| Сцена ✅ | `Scenes/Battle.unity` | одна сцена матча: стол аукциона + доска боя, плавный переход | `Scenes/*` |

## 3. Добавить

**Ядро (Core, без UnityEngine):**
- `Match/`: `MatchState` (счёт до 2 побед, номер раунда, кто первый, переигровка после ничьей, сброс между раундами), команды переходов фаз.
- `Auction/`: `AuctionState` (монеты, карты 0/7, колода аукциона, лот, ставка, чей ход), команды `PlaceBid`, `Pass`; свободный и ограниченный режимы; все особые ситуации из таблицы GDD §2; генерация пула: 6 юнитов (по 2 копии 3 типов) + 8 способностей, невыпавшие способности гарантированно в следующем раунде.
- `Shapes/`: `IAreaShape` + `Point`, `Horizontal`, `Vertical`, `Diagonal` (вариант A/B), `Square3x3`, `AllBoard`.
- `Effects/`: `StunEffect` (+ статус оглушения у `Unit` и хук хода), `SummonAroundEffect` (миньоны мага, действуют сразу), урон/лечение по области.
- Карты: Маг (5 маны, 4/1), Миньон мага (не карта, 1/1), 9 способностей (Фаербол, Хил, Стан × формы).
- `IAuctionBidder` в `Fortuna.AI`: оценка ценности лота и решение «повысить на N / пас / взять бесплатно».

**Unity (Game):**
- Сцена аукциона по референсу: тёмный стол, свечи, карты на «старой бумаге», монеты, лот в центре, колода рубашкой вверх со счётчиком, тасовка на сцене, плашки участников, кнопки +1/+2/+5, «Пас», «Поставить», номер раунда. Камера сверху вниз.
- Переход аукцион → бой на той же сцене (аукцион уезжает по столу, доска выкатывается), ввод заблокирован.
- Матч: счёт раундов, сцена ничьей, экран конца матча.
- Бой: прицеливание способностей (превью области, выбор диагонали), индикатор стана, появление миньонов мага, видимая рука бота.
- `MatchConfig`, `CardDefinition` (ScriptableObject), ассет пула способностей.

**Тесты:** аукцион (торги и каждая особая ситуация, оба режима), матч (до 2 побед, очередность, ничья), формы, стан, маг, хилер, бот аукциона.

## 4. Удалить

| Что | Файлы |
|---|---|
| Колода в бою, добор, сгорание, урон за пустую колоду | `Core/Rules/CardDrawRules.cs`, `Core/Turns/DrawCardHook.cs`, поля `Deck*`, `StartingHandSize`, `MaxHandSize`, `CardsDrawnPerTurn`, `EmptyDeckDamage` в `GameRules`/`PlayerState`, события `CardDrawn`, `CardBurned`, `CardDrawFailed` |
| Replace | `Core/Commands/ReplaceCommand.cs`, `Core/Turns/ResetReplaceHook.cs`, `ReplacesPerTurn`, `CardReplaced`, кнопка «Заменить карту» в `Game/UI/ActionPanel.cs` |
| Карты Удар и Взрыв (заменяются пулом способностей) | `Core/Cards/DefaultCards.cs` (переписать), `Data/Cards/Strike.asset`, `Blast.asset`, `Core/Effects/AreaDamageEffect.cs` (→ урон + форма «всё поле») |
| Старые конфиги | `Game/Data/RulesAsset.cs`, `Data/Rules.asset` (→ `MatchConfig`) |
| Тесты устаревших правил | `Tests/EditMode/DeckTests.cs`, части `PlayCardTests`, `MatchSetupTests`, `TurnInteractionTests` (Replace) |
| Старый диздок как источник правил | `Дизайн-документ тактическая игра 5×9 (Unity 6).md` — оставить файл, но не использовать (решение за пользователем) |

## 5. Ассеты

**Используем:** `character-knight` (игрок), плитки и колонны `kenney_mini-arena` (доска), `table`, `coin`, `chest`, `barrel`, `banner`, `potion`, `pot` из `kenney_mini-dungeon` (стол аукциона и декор), анимации общего скелета mini-characters.

**Не используем:** `kenney_cube-pets` (стиль не подходит), `kenney_modular-dungeon-kit` (коридоры/комнаты не нужны), бытовые персонажи mini-characters (male/female/worker и т. п.) и `aid-*`.

**Не хватает:**
| Нужно по GDD | Есть ли | Временная замена |
|---|---|---|
| Скелеты для юнитов бота | нет ни в одном паке | `character-zombie` / `character-orc` или тонированный рыцарь — до получения моделей |
| Разные модели рыцарей для генерала / миньона / хилера / мага | один `character-knight` | масштаб + цвет кольца + значок типа |
| Демон-противник на заднем плане | нет | `character-orc` крупно или силуэт |
| Свечи | нет | цилиндр + точечный свет |
| Большой тёмный деревянный стол, «старая бумага» карт, рубашка карты, иллюстрации карт | нет текстур | примитивы с цветом; текстуры можно подключить через `VisualConfig` |
| Шрифт в стиле референса | только LiberationSans (TMP) | LiberationSans |

## 6. Вопросы

**Отвечены (перенесены в CLAUDE.md → «Уточнения»):**
1. Камера боя — наклон 50–60°.
2. «Точка» и «3×3» — любая клетка доски.
3. Стан на своём ходу — пропускает остаток этого хода и следующий свой ход.
4. Режим аукциона — по умолчанию свободный, меняется в `MatchConfig`.
5. 8 способностей все разные; после ничьей набор генерируется заново.
6. Скелеты — замена из имеющихся ассетов (`character-zombie`).
7. Ветка — `feature/auction-gdd`.

8. Горизонталь / вертикаль — весь ряд / столбец через выбранную клетку, от края до края.
9. Пат бота (генералы по 1 HP рядом, бот не идёт на ничью) — лимит ходов: по умолчанию выключен, включается в `MatchConfig`; по лимиту побеждает больший HP генерала, поровну — ничья (`TurnLimitHook`, `StateChecks.EndByTurnLimit`).

**Открыты (этап 3 реализован по толкованию ниже, подтвердите или поправьте):**
- Очередь открывающего меняется на каждом лоте, включая лоты, ушедшие бесплатно (лимит, 0 монет).
- У обоих 0 монет: «по очереди» = карту получает тот, чья очередь открывать лот (кто набрал лимит — пропускается).
- У соперника 0 монет: «взять бесплатно» — это `PlaceBid` со ставкой 0, отдельной команды нет.

## 7. Итерация 2 (`Исправления и новые фичи итерация 2.md`)

| Пункт | Статус | Причина в коде (до исправления) | Что сделано | Файлы |
|---|---|---|---|---|
| 1.1 Карты кончаются | ✅ этап 1 | `GameEngine.StartBattle` клал в руку все 7 карт, `PlayCardCommand` удалял сыгранную насовсем, добора не было | Колода стороны (`PlayerState.Deck`), рука `HandSize` = 4, добор в начале своего хода (`DrawHandHook` → `HandRules.FillHand`), сыгранная карта сразу в колоду | `Core/Model/PlayerState.cs`, `GameRules.cs`, `Core/Engine/GameEngine.cs`, `Core/Commands/PlayCardCommand.cs`, `Core/Rules/HandRules.cs`, `Core/Turns/DrawHandHook.cs`, `TurnSystem.cs`, `Game/Data/MatchConfig.cs` |
| 1.2 Призыв мага | ✅ этап 1 | `SummonEffect.Apply` перебирал только клетки «плюса» и пропускал занятые | Занятые/заграничные клетки плюса заменяются случайными свободными из 8 вокруг мага, всего ≤ `SummonCount` | `Core/Effects/SummonEffect.cs`, `Game/Data/CardDefinition.cs`, `Game/UI/CardText.cs` |
| 1.3 Ставки | ✅ этап 1 | `AuctionBidInput.Total` = `CurrentBid + Raise`: ставка соперника подставлялась в свою, кнопки прибавляли к ней | Набор с 0, кнопки набирают полную ставку, `CheckPlace` → окно с объяснением | `Core/Interaction/AuctionBidInput.cs`, `Game/Auction/AuctionInputController.cs`, `AuctionHud.cs` |
| 2.5 Сила по области | ✅ этап 2 | Урон/лечение одинаковы для любой формы | Точка 3, линия/диагональ/3×3 — 2, всё поле — 1 (огненный шар и лечение); лечение Хилера при призыве остаётся 2. Числа в ассетах карт | `Core/Cards/DefaultCards.cs`, `Data/Cards/*.asset` |
| 2.4 Баф атаки | ✅ этап 2 | Не было эффекта | Карты «Баф +2» (2 маны) и «Баф +3» (3 маны): один юнит, свой или вражеский, не генерал; +атака до конца боя, бафы складываются. В пуле 11 способностей, на аукцион 8 | `Core/Effects/AttackBuffEffect.cs`, `Core/Rules/BuffRules.cs`, `Core/Cards/TargetRequirement.cs` (`NonGeneralUnit`), `GameEvents.cs` (`UnitAttackChanged`), `Game/Data/CardDefinition.cs`, `UnitPresenters.cs`, `UnitView.cs`, `CardText.cs`, `Data/Cards/BuffAttack2/3.asset`, `AbilityPool.asset` |
| 2.1 / 2.2 Подсветка, стрелка, камера 45° | ✅ этап 3 | Подсветка только после клика и только в свой ход, клетки отдельными квадратами с зазором, путь — подсветкой клеток; камеры 55° / 80° | Ходы при наведении на своего (белый) и врага (красный), в любой ход; сплошная заливка + общий контур; жёлтый выбор клетки карты; клик закрепляет, стрелка по клеткам пути; камеры 45° / 90° | `Core/Interaction/TurnInteraction.cs` (`GetMovePreview`), `Core/Interaction/RegionOutline.cs`, `Game/Board/BoardView.cs`, `Game/Input/PlayerInputController.cs`, `Game/Config/VisualConfig.cs`, камеры и сцены |
| 2.3 Карта крупным планом | ✅ этап 4 | Карта молча исчезала из руки, эффект сразу | Карта игрока и бота подлетает к камере, держится 1,5 с (Inspector), клик/клавиша — пропуск, ввод заблокирован; лицо карты общее с рукой (`CardFace`) | `Game/Presentation/CardShowcasePresenter.cs`, `CardShowcaseTimer.cs`, `EventPlayer.cs` (`first`), `Game/UI/CardFace.cs`, `HandView.cs`, `BattleController.cs`, `VisualConfig.cs` |

**Открытые вопросы итерации 2** (до ответа код этапов 2–3 по ним не писать):
- ~~В5 против §2.1: у врага показывать только ходы или ещё зону атаки (бледнее)?~~ Ответ: только ходы.
- ~~В9 против §2.4: можно ли бафать генералов?~~ Ответ: нельзя.

## 8. Итерация 3 — FIXES_v2 (`FIXES_v2-Решения-(актуально).md.md`)

Порядок разработки (раздел 9 решений): 1 — переключатели, Setup, лог; 2 — Буря, сужение, маг, возврат карт, скорость; 3 — предпросмотр, атака в один клик, интерфейс, режим ставки; 4 — оверхил, занятие клетки, рост по раундам, перки, тайный лот, game feel.

| Этап | Статус | Что сделано | Файлы |
|---|---|---|---|
| 1. Переключатели, Setup, лог | ✅ | `ExperimentalRules` (все переключатели и числа, в ядре); профили Classic / Experimental / Custom в `MatchConfig`; `Tools → Game → Setup` (только недостающее) и `Tools → Game → Reset Numbers To Defaults…`; лог катки (JSON + сводка, `MatchLogs/`) | `Core/Match/ExperimentalRules.cs`, `MatchLog.cs`, `MatchEngine.cs` (`Emitted`, `Seed`), `Game/Data/ExperimentalSettings.cs`, `MatchConfig.cs`, `Game/Debugging/MatchLogWriter.cs`, `Scripts/Editor/GameSetup.cs` |
| 2. Темп | ✅ | Буря (конец раунда боя, победа по HP до удара); сужение поля 9→7→5 (режимы Shift / Damage / Death, подсветка за раунд, генералы первыми, «нет свободных клеток»); маг: меньше миньонов, ждут, только крест; возврат карты юнита только после его гибели (рука может быть <4 или пуста); бот видит Бурю и обречённые клетки; скорость 1x/2x/3x (по умолчанию 2x), пропуск клика, одновременные урон и смерти | `Core/Rules/ShrinkRules.cs`, `Core/Turns/BattleClockHook.cs`, `Core/Events/BattleClockEvents.cs`, `Board.cs` (MinCol/MaxCol), `GameState.cs` (привязка карт, tie-break), `SummonEffect.cs`, `PlayCardCommand.cs`, `AI/PositionEvaluator.cs`, `Game/Presentation/BattleClockPresenters.cs`, `AnimationSpeedControl.cs`, `EventPlayer.cs`, `BoardView.cs` |
| 3. Интерфейс | ✅ | Режим ставки KeepMyLast (своя прошлая ставка в пределах лота; «Сброс» возвращает к ней); предпросмотр урона по наведению (цифры, смерть, контратака, лечение — симуляция на копии, `PreviewRules`); атака в один клик (`AttackPlanner`: подход + удар); увеличение карты в руке; кнопка «Карты соперника» (рука + колода) | `Core/Interaction/AuctionBidInput.cs`, `ActionPreview.cs`, `AttackPlanner.cs`, `TurnInteraction.cs`, `Game/UI/PreviewOverlay.cs`, `OpponentCardsPanel.cs`, `HandView.cs`, `Input/PlayerInputController.cs`, `Auction/AuctionInputController.cs` |
| 4. Контент | ✅ | Оверхил (потолок +3, не генерал), занять клетку убитого (только атакой, если атакующий жив), рост по раундам (монеты 20/24/28, мана, макс. мана, бонус проигравшему +3, переигровка с теми же числами), 6 перков (выбор проигравшего из 3, фаза `PerkChoice`, Инициатива даёт и первого игрока, и открывающего лот), тайные лоты (видно только тип; Разведка видит карту; открытие после продажи), game feel (крупные цифры урона, пауза и тряска на убийстве, счётчик ×N с тоном, «ПРОДАНО», красные края и сердцебиение при Буре и низком HP генерала; громкость и выключение в `VisualConfig`) | `Core/Match/Perks.cs`, `MatchEngine.cs`, `Core/Auction/*`, `Core/Model/Unit.cs`, `GameRules.cs`, `AttackCommand.cs`, `AI/AuctionBidder.cs` (`PerkChooser`), `Game/UI/PerkPanel.cs`, `Game/Presentation/GameFeelPresenters.cs`, `Game/Auction/*`, `Tests/EditMode/Stage4Tests.cs` |

Принятые варианты по вопросам 1–13 записаны в `CLAUDE.md` (раздел «FIXES_v2»).
