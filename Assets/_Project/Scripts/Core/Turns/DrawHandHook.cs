using Fortuna.Core.Engine;
using Fortuna.Core.Rules;

namespace Fortuna.Core.Turns
{
    /// <summary>В начале своего хода рука добирается до GameRules.HandSize из колоды (сыгранные карты заменяются).</summary>
    public sealed class DrawHandHook : ITurnStartHook
    {
        public void OnTurnStart(GameContext context, PlayerId player) => HandRules.FillHand(context, player);
    }
}
