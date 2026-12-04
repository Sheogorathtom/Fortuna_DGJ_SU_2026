using Fortuna.Core.Rules;

namespace Fortuna.Core.Effects
{
    /// <summary>Лечение выбранной цели (хилер при призыве). Не выше максимума HP. Без цели — ничего.</summary>
    public sealed class HealEffect : IEffect
    {
        public int Amount { get; }

        public HealEffect(int amount) => Amount = amount;

        public void Apply(EffectContext context)
        {
            if (context.Target == null) return;
            HealRules.Heal(context.Game, context.Target, Amount, context.SourceId);
        }
    }
}
