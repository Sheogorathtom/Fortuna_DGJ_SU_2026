using Fortuna.Core.Engine;
using Fortuna.Core.Events;

namespace Fortuna.Core.Rules
{
    /// <summary>
    /// Единая точка бафа атаки (итерация 2 §2.4): атака растёт до конца боя, бафы складываются,
    /// генералов бафать нельзя, HP не меняется.
    /// </summary>
    public static class BuffRules
    {
        public static void BuffAttack(GameContext context, Unit target, int amount)
        {
            if (amount <= 0 || !target.IsAlive || target.IsGeneral) return;

            target.Attack += amount;
            context.Emit(new UnitAttackChanged(target.Id, amount, target.Attack));
        }
    }
}
