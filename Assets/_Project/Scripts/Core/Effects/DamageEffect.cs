using Fortuna.Core.Rules;

namespace Fortuna.Core.Effects
{
    /// <summary>Урон выбранной цели (Удар).</summary>
    public sealed class DamageEffect : IEffect
    {
        public int Amount { get; }

        public DamageEffect(int amount) => Amount = amount;

        public void Apply(EffectContext context)
        {
            if (context.Target == null) return;
            DamageRules.Deal(context.Game, context.Target, Amount, context.SourceId);
        }
    }
}
