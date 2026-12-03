using Fortuna.Core.Cards;
using Fortuna.Core.Effects;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Rules;

namespace Fortuna.Core.Commands
{
    /// <summary>
    /// Сыграть карту из руки. Карта юнита: призыв в Placement, затем эффекты при призыве (хилер лечит Target).
    /// Способность: эффекты на Target (Удар) или без цели (Взрыв). Мана общая для обоих типов.
    /// </summary>
    public sealed class PlayCardCommand : ICommand
    {
        public PlayerId Issuer { get; }
        public CardInstanceId CardId { get; }
        /// <summary>Клетка призыва (только для карт юнитов).</summary>
        public GridPos? Placement { get; }
        /// <summary>Цель эффекта; UnitId.None — без цели.</summary>
        public UnitId TargetId { get; }

        public PlayCardCommand(PlayerId issuer, CardInstanceId cardId, GridPos? placement, UnitId targetId)
        {
            Issuer = issuer;
            CardId = cardId;
            Placement = placement;
            TargetId = targetId;
        }

        public static PlayCardCommand Summon(PlayerId issuer, CardInstanceId cardId, GridPos cell, UnitId target = default) =>
            new PlayCardCommand(issuer, cardId, cell, target);

        public static PlayCardCommand Cast(PlayerId issuer, CardInstanceId cardId, UnitId target = default) =>
            new PlayCardCommand(issuer, cardId, null, target);

        public ValidationResult Validate(GameContext context) => Validate(context, out _, out _);

        public void Execute(GameContext context)
        {
            Validate(context, out var card, out var target);
            var state = context.State;
            var player = state.GetPlayer(Issuer);
            var definition = card.Definition;

            player.TrySpendMana(definition.ManaCost);
            player.HandCards.Remove(card);
            context.Emit(new CardPlayed(Issuer, card.Id, definition.Id, definition.ManaCost, Placement, target?.Id ?? UnitId.None));
            context.Emit(new ManaChanged(Issuer, player.Mana, player.MaxMana));

            var sourceId = UnitId.None;
            if (definition.Kind == CardKind.Unit)
            {
                var unit = state.SpawnUnit(Issuer, definition.UnitStats, Placement.Value, summoningSick: true);
                context.Emit(new UnitSpawned(unit.Id, Issuer, unit.DefinitionId, unit.Position, unit.Hp, unit.Attack));
                sourceId = unit.Id;
            }

            var effectContext = new EffectContext(context, Issuer, sourceId, target);
            foreach (var effect in definition.Effects)
                effect.Apply(effectContext);
        }

        private ValidationResult Validate(GameContext context, out CardInstance card, out Unit target)
        {
            card = null;
            target = null;

            var result = CommandGuards.IsIssuersTurn(context, Issuer);
            if (!result.IsValid) return result;

            var player = context.State.GetPlayer(Issuer);
            card = player.FindInHand(CardId);
            if (card == null) return ValidationResult.Fail(RuleViolation.CardNotInHand, $"{CardId} is not in {Issuer}'s hand.");

            var definition = card.Definition;
            if (!player.CanAfford(definition.ManaCost))
                return ValidationResult.Fail(RuleViolation.NotEnoughMana, $"{definition.Id} costs {definition.ManaCost}, have {player.Mana}.");

            if (definition.Kind == CardKind.Unit)
            {
                result = ValidatePlacement(context);
                if (!result.IsValid) return result;
            }

            return TargetingRules.Validate(context.State, definition.Target, TargetId, out target);
        }

        private ValidationResult ValidatePlacement(GameContext context)
        {
            if (!Placement.HasValue) return ValidationResult.Fail(RuleViolation.PlacementRequired);

            var cell = Placement.Value;
            var board = context.State.Board;
            if (!board.IsInside(cell)) return ValidationResult.Fail(RuleViolation.OutOfBoard, $"{cell} is outside the board.");
            if (!board.IsEmpty(cell)) return ValidationResult.Fail(RuleViolation.CellOccupied, $"{cell} is occupied.");
            if (!SummonRules.IsValidSummonCell(context.State, Issuer, cell))
                return ValidationResult.Fail(RuleViolation.InvalidSummonCell, $"{cell} is not next to any of {Issuer}'s units.");

            return ValidationResult.Ok;
        }
    }
}
