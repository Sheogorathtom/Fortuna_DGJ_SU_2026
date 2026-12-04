using Fortuna.Core.Rules;

namespace Fortuna.Core.Effects
{
    /// <summary>Оглушение всех юнитов в области (Стан). Длительность и особый случай «свой в свой ход» — в StunRules.</summary>
    public sealed class StunEffect : IEffect
    {
        /// <summary>Сколько своих ходов пропускает оглушённый (по GDD — 1).</summary>
        public int Turns { get; }

        public StunEffect(int turns = 1) => Turns = turns;

        public void Apply(EffectContext context)
        {
            foreach (var unit in context.UnitsInArea())
                StunRules.Stun(context.Game, unit, Turns, context.SourceId);
        }
    }
}
