using Fortuna.Core.Rules;

namespace Fortuna.Core.Effects
{
    /// <summary>Лечение всех юнитов в области (Хил, Хилер). Не выше максимума HP.</summary>
    public sealed class HealEffect : IEffect
    {
        public int Amount { get; }

        public HealEffect(int amount) => Amount = amount;

        public void Apply(EffectContext context)
        {
            foreach (var unit in context.UnitsInArea())
                HealRules.Heal(context.Game, unit, Amount, context.SourceId);
        }
    }
}
