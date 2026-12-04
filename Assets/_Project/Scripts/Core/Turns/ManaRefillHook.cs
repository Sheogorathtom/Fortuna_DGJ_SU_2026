using System;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;

namespace Fortuna.Core.Turns
{
    /// <summary>
    /// Мана: в первый свой ход — стартовое значение (2 у первого игрока, 3 у второго),
    /// дальше максимум растёт на ManaGrowthPerTurn до MaxMana. Запас восполняется полностью, остаток не копится.
    /// </summary>
    public sealed class ManaRefillHook : ITurnStartHook
    {
        public void OnTurnStart(GameContext context, PlayerId player)
        {
            var rules = context.Rules;
            var state = context.State.GetPlayer(player);

            int maxMana = state.TurnsStarted <= 1
                ? rules.GetStartingMana(player, context.State.FirstPlayer)
                : Math.Min(state.MaxMana + rules.ManaGrowthPerTurn, rules.MaxMana);

            state.RefillMana(maxMana);
            context.Emit(new ManaChanged(player, state.Mana, state.MaxMana));
        }
    }
}
