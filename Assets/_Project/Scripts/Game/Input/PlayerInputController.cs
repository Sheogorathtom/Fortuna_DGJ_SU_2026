using System;
using System.Collections.Generic;
using System.Linq;
using Fortuna.Core;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Events;
using Fortuna.Core.Interaction;
using Fortuna.Game.Config;
using Fortuna.Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace Fortuna.Game.Input
{
    /// <summary>
    /// Мышь и UI → TurnInteraction (чистая логика в Core) → ICommand → BattleController.Execute.
    /// Здесь только «железо»: луч из камеры в клетку, кнопки, перерисовка подсветки и руки.
    /// Пока проигрываются анимации или ходит противник, ввод игнорируется.
    /// </summary>
    [RequireComponent(typeof(BattleController))]
    public sealed class PlayerInputController : MonoBehaviour
    {
        [SerializeField] private PlayerId _side = PlayerId.Left;
        [SerializeField] private Camera _camera;

        private BattleController _battle;
        private TurnInteraction _interaction;
        private HandView _hand;
        private ActionPanel _actions;
        private UnitTooltip _tooltip;
        private PreviewOverlay _preview;
        private GameOverPanel _gameOver;
        private VisualConfig _config;
        private GridPos? _hover;
        private bool _lastCanAct;
        private bool _dirty = true;

        public PlayerId Side => _side;

        private void Awake()
        {
            _battle = GetComponent<BattleController>();
            _battle.Initialized += OnBattleInitialized;
        }

        private void OnDestroy()
        {
            if (_battle != null) _battle.Initialized -= OnBattleInitialized;
        }

        private void OnBattleInitialized(BattleController battle)
        {
            if (_camera == null) _camera = Camera.main;
            EnsureEventSystem();

            _config = battle.Presentation.Config;
            _interaction = new TurnInteraction(_side);
            battle.Showcase.BottomSide = _side;
            var canvas = battle.Presentation.Hud.transform;

            _hand = HandView.Create(canvas, _config, battle.Engine.Rules, _side);
            _hand.Install(battle.Events);
            HandView.CreateOpponent(canvas, _config, battle.Engine.Rules, _side.Opponent()).Install(battle.Events);
            _hand.CardClicked += id =>
            {
                battle.Sound?.Play(battle.Sound.Config?.CardPick);
                Submit(_interaction.ClickCard(battle.Engine, id));
            };

            _actions = ActionPanel.Create(canvas, _config);
            _actions.EndTurnClicked += () => Submit(_interaction.EndTurn(battle.Engine));
            _actions.RotateClicked += Rotate;

            _tooltip = UnitTooltip.Create(canvas, _config, battle.Engine.Rules);
            var experimental = battle.Engine.Rules.Experimental;
            if (experimental.DamagePreview) _preview = PreviewOverlay.Create(canvas, _config);
            if (experimental.OpponentDeckButton)
                new OpponentCardsPanel(canvas, _config, _side, side => battle.Engine.State.GetPlayer(side));
            if (battle.Standalone) // в сцене матча итог раунда показывает MatchController
            {
                _gameOver = GameOverPanel.Create(canvas, _config);
                _gameOver.RestartClicked += battle.Restart;
                battle.Events.On<GameOver>(e => _gameOver.Show(e.Winner, _side, battle.Engine.State.TurnNumber));
            }

            battle.Events.Idle += () => _dirty = true;
        }

        private void Update()
        {
            if (_interaction == null || _battle.Engine == null) return;

            bool canAct = CanAct;
            if (canAct != _lastCanAct) { _lastCanAct = canAct; _dirty = true; }

            var hover = PointerCell();
            if (!Nullable.Equals(hover, _hover)) { _hover = hover; _dirty = true; }

            if (canAct) HandleInput(hover);
            if (_dirty) Redraw(canAct);
            UpdateTooltip(hover);
        }

        /// <summary>Подсказка показывается, только когда анимации доиграли (иначе состояние ядра опережает картинку).</summary>
        private void UpdateTooltip(GridPos? hover)
        {
            var state = _battle.Engine.State;
            var unit = hover.HasValue && !_battle.IsBusy && !state.IsOver ? state.GetUnitAt(hover.Value) : null;
            if (unit == null || Mouse.current == null) { _tooltip.Hide(); return; }
            _tooltip.Show(unit, state, Mouse.current.position.ReadValue());
        }

        private bool CanAct => !_battle.IsBusy && _interaction.CanAct(_battle.Engine);

        private void HandleInput(GridPos? hover)
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;

            bool cancel = (mouse != null && mouse.rightButton.wasPressedThisFrame)
                          || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame);
            if (cancel) { _interaction.Cancel(); _dirty = true; return; }

            if (keyboard != null && keyboard.qKey.wasPressedThisFrame) Rotate();

            if (mouse != null && mouse.leftButton.wasPressedThisFrame && hover.HasValue && !IsPointerOverUi())
                SubmitAll(_interaction.ClickCellCommands(_battle.Engine, hover.Value));
        }

        private void Rotate()
        {
            if (!CanAct) return;
            _interaction.CycleVariant(_battle.Engine);
            _dirty = true;
        }

        /// <summary>Несколько команд подряд («подойти и ударить»): проверка очереди один раз, дальше команды идут одна за другой.</summary>
        private void SubmitAll(IReadOnlyList<ICommand> commands)
        {
            _dirty = true;
            if (commands == null || commands.Count == 0 || !CanAct) return;
            foreach (var command in commands)
                if (!_battle.Execute(command).IsAccepted) break;
        }

        private void Submit(ICommand command)
        {
            _dirty = true;
            if (command == null || !CanAct) return;
            _battle.Execute(command);
        }

        // ---------- Отрисовка ----------

        private void Redraw(bool canAct)
        {
            _dirty = false;
            var engine = _battle.Engine;
            var board = _battle.Presentation.Board;
            board.ClearHighlights();
            _preview?.Hide();

            if (canAct) _interaction.Sync(engine);
            if (!_battle.IsBusy && !engine.State.IsOver)
            {
                if (canAct && _hover.HasValue) board.Highlight(new[] { _hover.Value }, _config.HighlightHover);

                // Ходы юнита (§2.1): наведение — свой белым, враг красным, в любой ход; клик по своему закрепляет.
                var preview = _interaction.GetMovePreview(engine, _hover);
                if (!preview.IsNone && preview.Cells.Count > 0)
                    board.ShowRegion(preview.Cells.Concat(new[] { preview.Origin }),
                        preview.IsOwn ? _config.RegionOwnFill : _config.RegionEnemyFill,
                        preview.IsOwn ? _config.RegionOwnOutline : _config.RegionEnemyOutline);

                if (canAct) DrawSelection(engine, board, preview);
                if (canAct && _preview != null) DrawActionPreview(engine, board);
            }
            UpdateExhausted(canAct);

            var player = engine.State.GetPlayer(_side);
            _hand.Refresh(id => IsAffordable(player, id), canAct ? _interaction.SelectedCard : CardInstanceId.None, canAct,
                dimAll: engine.State.IsOver, costOf: id => player.FindInHand(id) is var card && card != null ? player.CostOf(card.Definition) : 0);
            _actions.Refresh(
                canEndTurn: canAct,
                canRotate: canAct && _interaction.CanCycleVariant(engine),
                prompt: Prompt(canAct));
        }

        /// <summary>
        /// Выбор в свой ход: клетка выбранного, цели атаки, жёлтые области призыва и цели способности,
        /// превью области под мышью и стрелка пути (§2.2) к достижимой клетке.
        /// </summary>
        private void DrawSelection(Core.Engine.GameEngine engine, Board.BoardView board, MovePreview preview)
        {
            var highlights = _interaction.GetHighlights(engine);
            var targeting = highlights.Where(h => h.Kind == HighlightKind.Summon || h.Kind == HighlightKind.Target).Select(h => h.Cell).ToList();
            board.ShowRegion(targeting, _config.RegionTargetFill, _config.RegionTargetOutline);
            board.ShowRegion(highlights.Where(h => h.Kind == HighlightKind.Area).Select(h => h.Cell),
                _config.RegionAreaFill, _config.RegionTargetOutline);
            board.Highlight(highlights.Where(h => h.Kind == HighlightKind.Selected).Select(h => h.Cell), _config.HighlightSelected);
            board.Highlight(highlights.Where(h => h.Kind == HighlightKind.Attack).Select(h => h.Cell), _config.HighlightAttack);

            if (!_hover.HasValue) return;
            board.ShowRegion(_interaction.GetAreaPreview(engine, _hover.Value), _config.RegionAreaFill, _config.RegionTargetOutline);
            if (preview.IsPinned)
                board.ShowArrow(preview.Origin, _interaction.GetPathPreview(engine, _hover.Value), _config.ArrowColor);
        }

        /// <summary>Исход клика по клетке под мышью: подход (жёлтая клетка) и цифры над юнитами.</summary>
        private void DrawActionPreview(Core.Engine.GameEngine engine, Board.BoardView board)
        {
            var preview = _interaction.GetActionPreview(engine, _hover);
            if (preview.IsNone) return;
            if (preview.Approach.HasValue) board.ShowRegion(new[] { preview.Approach.Value }, _config.RegionTargetFill, _config.RegionTargetOutline);
            _preview.Show(preview, board, _camera);
        }

        /// <summary>В свой ход тускнеют кольца своих юнитов, которые уже сделали всё возможное.</summary>
        private void UpdateExhausted(bool canAct)
        {
            var state = _battle.Engine.State;
            foreach (var pair in _battle.Presentation.Units)
            {
                bool exhausted = canAct && state.TryGetUnit(pair.Key, out var unit) && unit.Owner == _side
                                 && !unit.CanMove && !unit.CanAttack;
                pair.Value.SetExhausted(exhausted);
            }
        }

        private static bool IsAffordable(PlayerState player, CardInstanceId id)
        {
            var card = player.FindInHand(id);
            return card != null && player.CanAfford(player.CostOf(card.Definition));
        }

        private string Prompt(bool canAct)
        {
            var state = _battle.Engine.State;
            if (state.IsOver) return _battle.Standalone ? "Match over — R for a new one" : "Battle over";
            if (!canAct) return state.CurrentPlayer == _side ? "" : "Opponent's turn…";

            switch (_interaction.Mode)
            {
                case InteractionMode.UnitSelected: return "Cell — move, enemy nearby — attack";
                case InteractionMode.CardPlacement: return "Pick a cell to summon (next to your units)";
                case InteractionMode.CardTarget:
                    if (_interaction.PendingPlacement.HasValue) return "Pick your unit to heal";
                    return _interaction.CanCycleVariant(_battle.Engine) ? "Pick a cell · Q — rotate diagonal" : "Pick a cell";
                case InteractionMode.CardConfirm: return "Click the board or the card to apply";
                case InteractionMode.CardUnaffordable: return "Not enough mana for this card";
                default: return "Pick a unit or card";
            }
        }

        // ---------- Мышь ----------

        private GridPos? PointerCell()
        {
            var mouse = Mouse.current;
            if (mouse == null || _camera == null || IsPointerOverUi()) return null;

            var board = _battle.Presentation.Board;
            var ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
            var plane = new Plane(Vector3.up, board.Center);
            if (!plane.Raycast(ray, out float distance)) return null;
            return board.TryWorldToGrid(ray.GetPoint(distance), out var cell) ? cell : (GridPos?)null;
        }

        private static bool IsPointerOverUi() =>
            EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }
}
