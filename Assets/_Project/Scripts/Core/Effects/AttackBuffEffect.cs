using Fortuna.Core.Rules;

namespace Fortuna.Core.Effects
{
    /// <summary>Баф атаки юнитам в области (итерация 2 §2.4: +2 / +3 одному юниту, свой или вражеский, не генерал).</summary>
    public sealed class AttackBuffEffect : IEffect
    {
        public int Amount { get; }

        public AttackBuffEffect(int amount)
        {
            if (amount < 1) throw new System.ArgumentOutOfRangeException(nameof(amount), "Buff must be >= 1.");
            Amount = amount;
        }

        public void Apply(EffectContext context)
        {
            foreach (var unit in context.UnitsInArea())
                BuffRules.BuffAttack(context.Game, unit, Amount);
        }
    }
}
