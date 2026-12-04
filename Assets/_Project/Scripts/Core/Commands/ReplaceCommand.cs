using Fortuna.Core.Cards;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;

namespace Fortuna.Core.Commands
{
    /// <summary>
    /// Replace (раз за ход, без маны): карта замешивается в колоду в случайное место,
    /// взамен берётся верхняя. Может вернуться та же карта.
    /// </summary>
    public sealed class ReplaceCommand : ICommand
    {
        public PlayerId Issuer { get; }
        public CardInstanceId CardId { get; }

        public ReplaceCommand(PlayerId issuer, CardInstanceId cardId)
        {
            Issuer = issuer;
            CardId = cardId;
        }

        public ValidationResult Validate(GameContext context)
        {
            var result = CommandGuards.IsIssuersTurn(context, Issuer);
            if (!result.IsValid) return result;

            var player = context.State.GetPlayer(Issuer);
            if (player.FindInHand(CardId) == null)
                return ValidationResult.Fail(RuleViolation.CardNotInHand, $"{CardId} is not in {Issuer}'s hand.");
            if (player.ReplacesUsedThisTurn >= context.Rules.ReplacesPerTurn)
                return ValidationResult.Fail(RuleViolation.ReplaceAlreadyUsed);

            return ValidationResult.Ok;
        }

        public void Execute(GameContext context)
        {
            var player = context.State.GetPlayer(Issuer);
            var hand = player.HandCards;
            var deck = player.DeckCards;
            var random = context.State.Random;

            var returned = player.FindInHand(CardId);
            int handIndex = hand.IndexOf(returned);
            hand.RemoveAt(handIndex);

            deck.Insert(random.Next(deck.Count + 1), returned);
            var drawn = deck[deck.Count - 1];
            deck.RemoveAt(deck.Count - 1);
            hand.Insert(handIndex, drawn);

            player.ReplacesUsedThisTurn++;
            context.Emit(new CardReplaced(Issuer, returned.Id, drawn.Id, drawn.Definition.Id, handIndex));
        }
    }
}
