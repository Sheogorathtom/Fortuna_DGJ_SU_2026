using Fortuna.Core.Rules;

namespace Fortuna.Core.Effects
{
    /// <summary>
    /// Урон всем юнитам в области (Фаербол). Весь урон наносится до проверки смертей,
    /// поэтому оба генерала могут погибнуть одновременно → ничья.
    /// </summary>
    public sealed class DamageEffect : IEffect
    {
        public int Amount { get; }

        public DamageEffect(int amount) => Amount = amount;

        public void Apply(EffectContext context)
        {
            foreach (var unit in context.UnitsInArea())
                DamageRules.Deal(context.Game, unit, Amount, context.SourceId);
        }
    }
}
