using System.Linq;
using Fortuna.Core.Rules;

namespace Fortuna.Core.Effects
{
    /// <summary>
    /// Урон всем юнитам на доске, включая своих и своего генерала (Взрыв).
    /// Весь урон наносится до проверки смертей, поэтому оба генерала могут погибнуть одновременно → ничья.
    /// </summary>
    public sealed class AreaDamageEffect : IEffect
    {
        public int Amount { get; }

        public AreaDamageEffect(int amount) => Amount = amount;

        public void Apply(EffectContext context)
        {
            var victims = context.Game.State.Units.ToList();
            foreach (var unit in victims)
                DamageRules.Deal(context.Game, unit, Amount, context.SourceId);
        }
    }
}
