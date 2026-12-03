using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Core.Rules;

namespace Fortuna.Core.Interaction
{
    public enum InteractionMode
    {
        /// <summary>Ничего не выбрано.</summary>
        Idle,
        /// <summary>Выбран свой юнит: клетки движения и цели атаки.</summary>
        UnitSelected,
        /// <summary>Выбрана карта юнита: выбрать клетку призыва.</summary>
        CardPlacement,
        /// <summary>Выбрать цель карты (после клетки призыва, если она нужна).</summary>
        CardTarget,
        /// <summary>Способность без цели (Взрыв): подтвердить кликом.</summary>
        CardConfirm,
        /// <summary>Карта выбрана, но на неё не хватает маны — доступен только Replace.</summary>
        CardUnaffordable,
    }

    public enum HighlightKind
    {
        Selected,
        Move,
        Attack,
        Summon,
        Target,
    }

    public readonly struct CellHighlight
    {
        public readonly GridPos Cell;
        public readonly HighlightKind Kind;

        public CellHighlight(GridPos cell, HighlightKind kind)
        {
            Cell = cell;
            Kind = kind;
        }
    }

    /// <summary>
    /// Логика ввода игрока без Unity: «что выбрано» и «во что превращается клик».
    /// View передаёт сюда клики по клеткам/картам/кнопкам и получает назад команду (или null),
    /// а для отрисовки — список подсвеченных клеток. Подсказки строятся из тех же правил,
    /// что проверяют команды, поэтому подсветка не расходится с тем, что примет движок.
    /// </summary>
    public sealed class TurnInteraction
    {
        public PlayerId Side { get; }
        public InteractionMode Mode { get; private set; }
        public UnitId SelectedUnit { get; private set; }
        public CardInstanceId SelectedCard { get; private set; }
        /// <summary>Клетка призыва, выбранная до шага цели.</summary>
        public GridPos? PendingPlacement { get; private set; }

        public TurnInteraction(PlayerId side) => Side = side;

        /// <summary>Сейчас можно действовать: ход этой стороны и партия не окончена.</summary>
        public bool CanAct(GameEngine engine) =>
            !engine.State.IsOver && engine.State.TurnNumber > 0 && engine.State.CurrentPlayer == Side;

        /// <summary>На шаге цели можно сыграть карту без цели.</summary>
        public bool CanSkipTarget(GameEngine engine) =>
            Mode == InteractionMode.CardTarget && SelectedDefinition(engine)?.Target.Mode == TargetMode.Optional;

        public bool CanReplace(GameEngine engine) =>
            CanAct(engine) && !SelectedCard.IsNone && PendingPlacement == null
            && engine.Validate(new ReplaceCommand(Side, SelectedCard)).IsValid;

        public void Cancel()
        {
            Mode = InteractionMode.Idle;
            SelectedUnit = UnitId.None;
            SelectedCard = CardInstanceId.None;
            PendingPlacement = null;
        }

        /// <summary>
        /// Сбросить выбор, который стал недействительным после выполнения команд
        /// (юнит погиб, карта ушла из руки, ход перешёл к другой стороне).
        /// </summary>
        public void Sync(GameEngine engine)
        {
            if (!CanAct(engine)) { Cancel(); return; }

            var state = engine.State;
            if (Mode == InteractionMode.UnitSelected &&
                (!state.TryGetUnit(SelectedUnit, out var unit) || unit.Owner != Side))
                Cancel();
            else if (!SelectedCard.IsNone && state.GetPlayer(Side).FindInHand(SelectedCard) == null)
                Cancel();
            else if (!SelectedCard.IsNone && PendingPlacement == null)
                SelectCard(engine, SelectedCard); // мана могла измениться — пересчитать шаг
        }

        // ---------- Ввод ----------

        public ICommand ClickCell(GameEngine engine, GridPos cell)
        {
            if (!CanAct(engine)) return null;
            var state = engine.State;
            var clicked = state.GetUnitAt(cell);

            switch (Mode)
            {
                case InteractionMode.UnitSelected:
                {
                    var unit = state.GetUnit(SelectedUnit);
                    if (clicked != null && clicked.Owner != Side && AttackRules.GetAttackableTargets(state, unit).Contains(clicked))
                        return new AttackCommand(Side, unit.Id, clicked.Id);
                    if (clicked == null && unit.CanMove && MovementRules.GetReachableCells(state, engine.Rules, unit).ContainsKey(cell))
                        return new MoveCommand(Side, unit.Id, cell);
                    if (clicked != null && clicked.Owner == Side && clicked.Id != unit.Id) { SelectUnit(clicked); return null; }
                    Cancel();
                    return null;
                }

                case InteractionMode.CardPlacement:
                {
                    if (!SummonRules.IsValidSummonCell(state, Side, cell))
                    {
                        Cancel();
                        if (clicked != null && clicked.Owner == Side) SelectUnit(clicked);
                        return null;
                    }

                    var definition = SelectedDefinition(engine);
                    if (definition.Target.Mode == TargetMode.None || !TargetingRules.GetValidTargets(state, definition.Target).Any())
                        return Finish(PlayCardCommand.Summon(Side, SelectedCard, cell));

                    PendingPlacement = cell;
                    Mode = InteractionMode.CardTarget;
                    return null;
                }

                case InteractionMode.CardTarget:
                {
                    var definition = SelectedDefinition(engine);
                    if (clicked == null || !definition.Target.Accepts(clicked)) return null; // ждём корректную цель или отмену
                    return Finish(BuildCardCommand(definition, clicked.Id));
                }

                case InteractionMode.CardConfirm:
                    return Finish(PlayCardCommand.Cast(Side, SelectedCard));

                default: // Idle, CardUnaffordable
                    Cancel();
                    if (clicked != null && clicked.Owner == Side) SelectUnit(clicked);
                    return null;
            }
        }

        public ICommand ClickCard(GameEngine engine, CardInstanceId cardId)
        {
            if (!CanAct(engine)) return null;

            if (cardId == SelectedCard)
            {
                if (Mode == InteractionMode.CardConfirm) return Finish(PlayCardCommand.Cast(Side, SelectedCard));
                Cancel();
                return null;
            }

            Cancel();
            SelectCard(engine, cardId);
            return null;
        }

        /// <summary>Сыграть карту без цели (только для необязательной цели).</summary>
        public ICommand SkipTarget(GameEngine engine) =>
            CanSkipTarget(engine) ? Finish(BuildCardCommand(SelectedDefinition(engine), UnitId.None)) : null;

        public ICommand Replace(GameEngine engine) =>
            CanReplace(engine) ? Finish(new ReplaceCommand(Side, SelectedCard)) : null;

        public ICommand EndTurn(GameEngine engine)
        {
            if (!CanAct(engine)) return null;
            Cancel();
            return new EndTurnCommand(Side);
        }

        // ---------- Подсветка ----------

        public List<CellHighlight> GetHighlights(GameEngine engine)
        {
            var result = new List<CellHighlight>();
            if (!CanAct(engine)) return result;
            var state = engine.State;

            switch (Mode)
            {
                case InteractionMode.UnitSelected:
                {
                    var unit = state.GetUnit(SelectedUnit);
                    result.Add(new CellHighlight(unit.Position, HighlightKind.Selected));
                    if (unit.CanMove)
                        foreach (var cell in MovementRules.GetReachableCells(state, engine.Rules, unit).Keys)
                            result.Add(new CellHighlight(cell, HighlightKind.Move));
                    foreach (var target in AttackRules.GetAttackableTargets(state, unit))
                        result.Add(new CellHighlight(target.Position, HighlightKind.Attack));
                    break;
                }

                case InteractionMode.CardPlacement:
                    foreach (var cell in SummonRules.GetSummonCells(state, Side))
                        result.Add(new CellHighlight(cell, HighlightKind.Summon));
                    break;

                case InteractionMode.CardTarget:
                    if (PendingPlacement.HasValue) result.Add(new CellHighlight(PendingPlacement.Value, HighlightKind.Selected));
                    foreach (var target in TargetingRules.GetValidTargets(state, SelectedDefinition(engine).Target))
                        result.Add(new CellHighlight(target.Position, HighlightKind.Target));
                    break;

                case InteractionMode.CardConfirm:
                    foreach (var unit in state.Units)
                        result.Add(new CellHighlight(unit.Position, HighlightKind.Target));
                    break;
            }
            return result;
        }

        /// <summary>
        /// Путь, по которому выбранный юнит пойдёт в клетку (для превью при наведении).
        /// Пусто, если юнит не выбран или клетка недостижима.
        /// </summary>
        public IReadOnlyList<GridPos> GetPathPreview(GameEngine engine, GridPos cell)
        {
            if (!CanAct(engine) || Mode != InteractionMode.UnitSelected) return new GridPos[0];
            if (!engine.State.TryGetUnit(SelectedUnit, out var unit) || !unit.CanMove) return new GridPos[0];
            var path = MovementRules.FindPath(engine.State, engine.Rules, unit, cell);
            return path != null ? path.Steps : (IReadOnlyList<GridPos>)new GridPos[0];
        }

        // ---------- Внутреннее ----------

        private void SelectUnit(Unit unit)
        {
            Cancel();
            Mode = InteractionMode.UnitSelected;
            SelectedUnit = unit.Id;
        }

        private void SelectCard(GameEngine engine, CardInstanceId cardId)
        {
            var player = engine.State.GetPlayer(Side);
            var card = player.FindInHand(cardId);
            if (card == null) { Cancel(); return; }

            SelectedCard = cardId;
            SelectedUnit = UnitId.None;
            PendingPlacement = null;

            var definition = card.Definition;
            if (!player.CanAfford(definition.ManaCost)) Mode = InteractionMode.CardUnaffordable;
            else if (definition.Kind == CardKind.Unit) Mode = InteractionMode.CardPlacement;
            else if (definition.Target.Mode == TargetMode.None) Mode = InteractionMode.CardConfirm;
            else Mode = InteractionMode.CardTarget;
        }

        private CardDefinition SelectedDefinition(GameEngine engine) =>
            engine.State.GetPlayer(Side).FindInHand(SelectedCard)?.Definition;

        private ICommand BuildCardCommand(CardDefinition definition, UnitId target) =>
            definition.Kind == CardKind.Unit
                ? PlayCardCommand.Summon(Side, SelectedCard, PendingPlacement.Value, target)
                : PlayCardCommand.Cast(Side, SelectedCard, target);

        private ICommand Finish(ICommand command)
        {
            Cancel();
            return command;
        }
    }
}
