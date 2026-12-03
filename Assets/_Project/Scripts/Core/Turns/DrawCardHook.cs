using Fortuna.Core.Engine;
using Fortuna.Core.Rules;

namespace Fortuna.Core.Turns
{
    /// <summary>Добор в конце своего хода (как в Duelyst). Поэтому первый игрок на старте первого хода не добирает.</summary>
    public sealed class DrawCardHook : ITurnEndHook
    {
        public void OnTurnEnd(GameContext context, PlayerId player)
        {
            for (int i = 0; i < context.Rules.CardsDrawnPerTurn; i++)
                CardDrawRules.Draw(context, player);
        }
    }
}
