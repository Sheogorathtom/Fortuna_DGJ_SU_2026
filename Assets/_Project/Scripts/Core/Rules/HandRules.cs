using Fortuna.Core.Engine;
using Fortuna.Core.Events;

namespace Fortuna.Core.Rules
{
    /// <summary>
    /// Добор руки (итерация 2, баг 1.1): пока в руке меньше GameRules.HandSize, берётся случайная карта
    /// из своей колоды. Случайность — только GameRandom состояния, поэтому бой детерминирован.
    /// </summary>
    public static class HandRules
    {
        public static void FillHand(GameContext context, PlayerId player)
        {
            var state = context.State;
            var side = state.GetPlayer(player);
            while (side.HandCards.Count < context.Rules.HandSize && side.DeckCards.Count > 0)
            {
                int index = state.Random.Next(side.DeckCards.Count);
                var card = side.DeckCards[index];
                side.DeckCards.RemoveAt(index);
                side.HandCards.Add(card);
                context.Emit(new CardDealt(player, card.Id, card.Definition.Id));
            }
        }
    }
}
