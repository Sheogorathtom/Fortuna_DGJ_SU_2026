using Fortuna.Core.Engine;
using Fortuna.Core.Events;

namespace Fortuna.Core.Rules
{
    /// <summary>
    /// Взять верхнюю карту колоды:
    /// колода пуста → генерал получает EmptyDeckDamage; рука полна → карта сгорает; иначе — в руку.
    /// </summary>
    public static class CardDrawRules
    {
        public static void Draw(GameContext context, PlayerId playerId)
        {
            var player = context.State.GetPlayer(playerId);
            var deck = player.DeckCards;

            if (deck.Count == 0)
            {
                context.Emit(new CardDrawFailed(playerId));
                var general = context.State.GetGeneral(playerId);
                if (general != null) DamageRules.Deal(context, general, context.Rules.EmptyDeckDamage, UnitId.None);
                return;
            }

            var card = deck[deck.Count - 1];
            deck.RemoveAt(deck.Count - 1);

            if (player.HandCards.Count >= context.Rules.MaxHandSize)
            {
                context.Emit(new CardBurned(playerId, card.Id, card.Definition.Id));
                return;
            }

            player.HandCards.Add(card);
            context.Emit(new CardDrawn(playerId, card.Id, card.Definition.Id));
        }
    }
}
