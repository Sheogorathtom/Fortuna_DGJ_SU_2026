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
        /// <summary>Выбрать цель карты: клетку способности или своего юнита для Хилера (после клетки призыва).</summary>
        CardTarget,
        /// <summary>Способность без цели (Хил по всему полю): подтвердить кликом.</summary>
        CardConfirm,
        /// <summary>Карта выбрана, но на неё не хватает маны (только подсветка в руке).</summary>
        CardUnaffordable,
    }

    public enum HighlightKind
    {
        Selected,
        Move,
        Attack,
        Summon,
        Target,
        /// <summary>Клетки, куда попадёт эффект карты.</summary>
        Area,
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

    /// <summary>Чьи ходы подсветить: юнит, его клетка, свой ли он, закреплён ли кликом, клетки движения.</summary>
    public readonly struct MovePreview
    {
        public static readonly MovePreview None = new MovePreview(UnitId.None, default, false, false, new GridPos[0]);

        public readonly UnitId Unit;
        public readonly GridPos Origin;
        public readonly bool IsOwn;
        public readonly bool IsPinned;
        public readonly IReadOnlyList<GridPos> Cells;

        public bool IsNone => Unit.IsNone;

        public MovePreview(UnitId unit, GridPos origin, bool isOwn, bool isPinned, IReadOnlyList<GridPos> cells)
        {
            Unit = unit;
            Origin = origin;
            IsOwn = isOwn;
            IsPinned = isPinned;
            Cells = cells;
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
        /// <summary>Выбранный вариант формы (диагональ «/» или «\»).</summary>
        public int Variant { get; private set; }

        public TurnInteraction(PlayerId side) => Side = side;

        /// <summary>Сейчас можно действовать: ход этой стороны и партия не окончена.</summary>
        public bool CanAct(GameEngine engine) =>
            !engine.State.IsOver && engine.State.TurnNumber > 0 && engine.State.CurrentPlayer == Side;

        /// <summary>У выбранной карты несколько вариантов формы — можно переключать.</summary>
        public bool CanCycleVariant(GameEngine engine) =>
            (Mode == InteractionMode.CardTarget || Mode == InteractionMode.CardConfirm)
            && (SelectedDefinition(engine)?.VariantCount ?? 1) > 1;

        public void Cancel()
        {
            Mode = InteractionMode.Idle;
            SelectedUnit = UnitId.None;
            SelectedCard = CardInstanceId.None;
            PendingPlacement = null;
            Variant = 0;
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
                    if (!definition.Target.IsRequired)
                        return Finish(PlayCardCommand.Summon(Side, SelectedCard, cell));

                    PendingPlacement = cell;
                    Mode = InteractionMode.CardTarget;
                    return null;
                }

                case InteractionMode.CardTarget:
                {
                    var definition = SelectedDefinition(engine);
                    if (!definition.Target.Accepts(state, Side, cell)) return null; // ждём корректную цель или отмену
                    return Finish(BuildCardCommand(definition, cell));
                }

                case InteractionMode.CardConfirm:
                    return Finish(PlayCardCommand.Cast(Side, SelectedCard, null, Variant));

                default: // Idle, CardUnaffordable
                    Cancel();
                    if (clicked != null && clicked.Owner == Side) SelectUnit(clicked);
                    return null;
            }
        }

        /// <summary>
        /// Клик по клетке с учётом атаки в один клик: враг не рядом, а юнит может подойти — вернуть «подойти + ударить».
        /// Без переключателя — как ClickCell (одна команда или ничего).
        /// </summary>
        public IReadOnlyList<ICommand> ClickCellCommands(GameEngine engine, GridPos cell)
        {
            if (CanAct(engine) && Mode == InteractionMode.UnitSelected && engine.Rules.Experimental.OneClickAttack)
            {
                var clicked = engine.State.GetUnitAt(cell);
                if (clicked != null && clicked.Owner != Side)
                {
                    var plan = AttackPlanner.Plan(engine, Side, SelectedUnit, clicked.Id);
                    if (plan != null) { Cancel(); return plan; }
                }
            }
            var command = ClickCell(engine, cell);
            return command == null ? new ICommand[0] : new[] { command };
        }

        /// <summary>
        /// Что произойдёт при клике по hover (предпросмотр урона, FIXES_v2 §7.1). Состояние и выбор не меняет;
        /// выключено переключателем DamagePreview — пусто.
        /// </summary>
        public ActionPreview GetActionPreview(GameEngine engine, GridPos? hover)
        {
            if (!engine.Rules.Experimental.DamagePreview || !hover.HasValue || !CanAct(engine)) return ActionPreview.None;
            var state = engine.State;
            var cell = hover.Value;

            switch (Mode)
            {
                case InteractionMode.UnitSelected:
                {
                    var target = state.GetUnitAt(cell);
                    if (target == null || target.Owner == Side || !state.TryGetUnit(SelectedUnit, out var unit)) return ActionPreview.None;
                    bool adjacent = AttackRules.GetAttackableTargets(state, unit).Contains(target);
                    if (!adjacent && !engine.Rules.Experimental.OneClickAttack) return ActionPreview.None;
                    return PreviewRules.Simulate(engine, AttackPlanner.Plan(engine, Side, unit.Id, target.Id), unit.Id);
                }
                case InteractionMode.CardTarget:
                {
                    var definition = SelectedDefinition(engine);
                    if (definition == null || !definition.Target.Accepts(state, Side, cell)) return ActionPreview.None;
                    return PreviewRules.Simulate(engine, new[] { BuildCardCommand(definition, cell) });
                }
                case InteractionMode.CardPlacement:
                {
                    var definition = SelectedDefinition(engine);
                    if (definition == null || definition.Target.IsRequired || !SummonRules.IsValidSummonCell(state, Side, cell)) return ActionPreview.None;
                    return PreviewRules.Simulate(engine, new ICommand[] { PlayCardCommand.Summon(Side, SelectedCard, cell) });
                }
                case InteractionMode.CardConfirm:
                    return PreviewRules.Simulate(engine, new ICommand[] { PlayCardCommand.Cast(Side, SelectedCard, null, Variant) });
                default:
                    return ActionPreview.None;
            }
        }

        public ICommand ClickCard(GameEngine engine, CardInstanceId cardId)
        {
            if (!CanAct(engine)) return null;

            if (cardId == SelectedCard)
            {
                if (Mode == InteractionMode.CardConfirm) return Finish(PlayCardCommand.Cast(Side, SelectedCard, null, Variant));
                Cancel();
                return null;
            }

            Cancel();
            SelectCard(engine, cardId);
            return null;
        }

        /// <summary>Следующий вариант формы (повернуть диагональ).</summary>
        public void CycleVariant(GameEngine engine)
        {
            if (!CanCycleVariant(engine)) return;
            Variant = (Variant + 1) % SelectedDefinition(engine).VariantCount;
        }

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
                {
                    if (PendingPlacement.HasValue) result.Add(new CellHighlight(PendingPlacement.Value, HighlightKind.Selected));
                    var requirement = SelectedDefinition(engine).Target;
                    // Любая клетка годится — подсвечивать всю доску незачем, область покажет превью при наведении.
                    if (requirement.Kind != TargetKind.Cell)
                        foreach (var cell in TargetingRules.GetValidTargetCells(state, Side, requirement))
                            result.Add(new CellHighlight(cell, HighlightKind.Target));
                    break;
                }

                case InteractionMode.CardConfirm:
                    foreach (var cell in TargetingRules.GetArea(state.Board, SelectedDefinition(engine), null, null, Variant))
                        result.Add(new CellHighlight(cell, HighlightKind.Area));
                    break;
            }
            return result;
        }

        /// <summary>
        /// Подсветка ходов (итерация 2, §2.1–2.2): чьи ходы показывать сейчас.
        /// Выбранный свой юнит закрепляет свою подсветку; иначе — юнит под мышью, свой или враг, в любой ход.
        /// Пока выбрана карта, ходы не показываются (идёт выбор клетки — жёлтая подсветка).
        /// </summary>
        public MovePreview GetMovePreview(GameEngine engine, GridPos? hover)
        {
            var state = engine.State;
            if (state.IsOver || state.TurnNumber == 0) return MovePreview.None;

            if (CanAct(engine))
            {
                if (Mode == InteractionMode.UnitSelected && state.TryGetUnit(SelectedUnit, out var selected))
                    return new MovePreview(selected.Id, selected.Position, true, true, GetUnitMoves(engine, selected));
                if (Mode != InteractionMode.Idle && Mode != InteractionMode.CardUnaffordable) return MovePreview.None;
            }

            var unit = hover.HasValue ? state.GetUnitAt(hover.Value) : null;
            if (unit == null || !unit.IsAlive) return MovePreview.None;
            return new MovePreview(unit.Id, unit.Position, unit.Owner == Side, false, GetUnitMoves(engine, unit));
        }

        /// <summary>
        /// Куда юнит может пойти. Свой в свой ход — что он может прямо сейчас (походил, атаковал,
        /// только что призван — ничего). Враг (и свой в ход соперника) — что сможет в свой ход:
        /// отметки этого хода не учитываются. Оглушённый — ничего.
        /// </summary>
        public IReadOnlyList<GridPos> GetUnitMoves(GameEngine engine, Unit unit)
        {
            if (unit == null || !unit.IsAlive || unit.IsStunned) return new GridPos[0];
            bool now = unit.Owner == Side && CanAct(engine);
            if (now && !unit.CanMove) return new GridPos[0];
            return MovementRules.GetReachableCells(engine.State, engine.Rules, unit).Keys.ToList();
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

        /// <summary>
        /// Клетки, куда попадёт эффект выбранной карты, если кликнуть по hover (для превью при наведении).
        /// Пусто, если клик по этой клетке карту не сыграет.
        /// </summary>
        public IReadOnlyList<GridPos> GetAreaPreview(GameEngine engine, GridPos hover)
        {
            if (!CanAct(engine) || SelectedCard.IsNone) return new GridPos[0];
            var state = engine.State;
            var definition = SelectedDefinition(engine);
            if (definition == null) return new GridPos[0];

            switch (Mode)
            {
                case InteractionMode.CardTarget:
                    return definition.Target.Accepts(state, Side, hover)
                        ? TargetingRules.GetArea(state.Board, definition, PendingPlacement, hover, Variant)
                        : new List<GridPos>();
                case InteractionMode.CardPlacement:
                    return !definition.Target.IsRequired && SummonRules.IsValidSummonCell(state, Side, hover)
                        ? TargetingRules.GetArea(state.Board, definition, hover, null, 0)
                        : new List<GridPos>();
                case InteractionMode.CardConfirm:
                    return TargetingRules.GetArea(state.Board, definition, null, null, Variant);
                default:
                    return new GridPos[0];
            }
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
            if (Variant >= card.Definition.VariantCount) Variant = 0;

            var definition = card.Definition;
            if (!player.CanAfford(player.CostOf(definition))) Mode = InteractionMode.CardUnaffordable;
            else if (definition.Kind == CardKind.Unit) Mode = InteractionMode.CardPlacement;
            else if (!definition.Target.IsRequired) Mode = InteractionMode.CardConfirm;
            else Mode = InteractionMode.CardTarget;
        }

        private CardData SelectedDefinition(GameEngine engine) =>
            engine.State.GetPlayer(Side).FindInHand(SelectedCard)?.Definition;

        private ICommand BuildCardCommand(CardData definition, GridPos target) =>
            definition.Kind == CardKind.Unit
                ? PlayCardCommand.Summon(Side, SelectedCard, PendingPlacement.Value, target)
                : PlayCardCommand.Cast(Side, SelectedCard, target, Variant);

        private ICommand Finish(ICommand command)
        {
            Cancel();
            return command;
        }
    }
}
