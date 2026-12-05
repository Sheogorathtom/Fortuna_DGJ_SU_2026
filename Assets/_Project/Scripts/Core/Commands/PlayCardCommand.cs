using Fortuna.Core.Cards;
using Fortuna.Core.Effects;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Rules;

namespace Fortuna.Core.Commands
{
    /// <summary>
    /// Сыграть карту из руки. Карта юнита: призыв в Placement, затем эффекты при призыве.
    /// Способность: эффекты на область формы от выбранной клетки Target (вариант формы — Variant).
    /// Мана общая для обоих типов.
    /// </summary>
    public sealed class PlayCardCommand : ICommand
    {
        public PlayerId Issuer { get; }
        public CardInstanceId CardId { get; }
        /// <summary>Клетка призыва (только для карт юнитов).</summary>
        public GridPos? Placement { get; }
        /// <summary>Выбранная цель-клетка; null — без цели.</summary>
        public GridPos? Target { get; }
        /// <summary>Вариант формы (0 — по умолчанию; у диагонали 0 = «/», 1 = «\»).</summary>
        public int Variant { get; }

        public PlayCardCommand(PlayerId issuer, CardInstanceId cardId, GridPos? placement, GridPos? target, int variant = 0)
        {
            Issuer = issuer;
            CardId = cardId;
            Placement = placement;
            Target = target;
            Variant = variant;
        }

        public static PlayCardCommand Summon(PlayerId issuer, CardInstanceId cardId, GridPos cell, GridPos? target = null) =>
            new PlayCardCommand(issuer, cardId, cell, target);

        public static PlayCardCommand Cast(PlayerId issuer, CardInstanceId cardId, GridPos? target = null, int variant = 0) =>
            new PlayCardCommand(issuer, cardId, null, target, variant);

        public ValidationResult Validate(GameContext context) => Validate(context, out _);

        public void Execute(GameContext context)
        {
            Validate(context, out var card);
            var state = context.State;
            var player = state.GetPlayer(Issuer);
            var definition = card.Definition;
            var target = definition.Target.IsRequired ? Target : null;
            var area = TargetingRules.GetArea(state.Board, definition, Placement, target, Variant);

            int cost = player.CostOf(definition);
            player.TrySpendMana(cost);
            if (definition.Kind == CardKind.Spell) player.AbilityDiscount = 0; // Сноровка: скидка только на первую способность
            player.HandCards.Remove(card);
            // Сыгранная карта сразу возвращается в колоду (может выпасть снова). С ReturnUnitCardOnDeath карта Мага
            // остаётся «на поле» и вернётся, когда его юнит погибнет (GameState.RemoveUnit). Для других юнитов — сразу.
            bool holdUntilDeath = definition.Kind == CardKind.Unit && definition.Id == Cards.CardIds.Mage
                && context.Rules.Experimental.ReturnUnitCardOnDeath;
            if (!holdUntilDeath) player.DeckCards.Add(card);
            context.Emit(new CardPlayed(Issuer, card.Id, definition.Id, cost,
                definition.Kind == CardKind.Unit ? Placement : null, target, Variant, area));
            context.Emit(new ManaChanged(Issuer, player.Mana, player.MaxMana));

            var sourceId = UnitId.None;
            if (definition.Kind == CardKind.Unit)
            {
                var unit = state.SpawnUnit(Issuer, definition.UnitStats, Placement.Value, summoningSick: true);
                context.Emit(new UnitSpawned(unit.Id, Issuer, unit.DefinitionId, unit.Position, unit.Hp, unit.Attack));
                sourceId = unit.Id;
                if (holdUntilDeath) state.BindCard(unit.Id, card);
            }

            var effectContext = new EffectContext(context, Issuer, sourceId, area);
            foreach (var effect in definition.Effects)
                effect.Apply(effectContext);
        }

        private ValidationResult Validate(GameContext context, out CardInstance card)
        {
            card = null;

            var result = CommandGuards.IsIssuersTurn(context, Issuer);
            if (!result.IsValid) return result;

            var player = context.State.GetPlayer(Issuer);
            card = player.FindInHand(CardId);
            if (card == null) return ValidationResult.Fail(RuleViolation.CardNotInHand, $"{CardId} is not in {Issuer}'s hand.");

            var definition = card.Definition;
            if (!player.CanAfford(player.CostOf(definition)))
                return ValidationResult.Fail(RuleViolation.NotEnoughMana, $"{definition.Id} costs {player.CostOf(definition)}, have {player.Mana}.");

            if (definition.Kind == CardKind.Unit)
            {
                result = ValidatePlacement(context);
                if (!result.IsValid) return result;
            }

            result = TargetingRules.ValidateTarget(context.State, Issuer, definition.Target, Target);
            if (!result.IsValid) return result;

            return TargetingRules.ValidateVariant(definition, Variant);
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
