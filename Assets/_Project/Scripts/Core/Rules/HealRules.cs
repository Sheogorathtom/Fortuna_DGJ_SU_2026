using Fortuna.Core.Engine;
using Fortuna.Core.Events;

namespace Fortuna.Core.Rules
{
    /// <summary>Единая точка лечения. HP никогда не поднимается выше максимума.</summary>
    public static class HealRules
    {
        public static void Heal(GameContext context, Unit target, int amount, UnitId sourceId)
        {
            if (amount <= 0 || !target.IsAlive) return;

            var experimental = context.Rules.Experimental;
            int healed = target.Heal(amount, experimental.Overheal ? experimental.OverhealCap : 0);
            context.Emit(new UnitHealed(target.Id, sourceId, healed, target.Hp));
        }
    }
}
