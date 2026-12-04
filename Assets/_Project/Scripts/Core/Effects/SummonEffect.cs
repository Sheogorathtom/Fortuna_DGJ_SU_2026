using Fortuna.Core.Events;

namespace Fortuna.Core.Effects
{
    /// <summary>
    /// Призыв юнитов заклинателя в свободные клетки области (Маг: миньоны сверху, снизу, слева, справа).
    /// Занятые клетки пропускаются; клетки за краем форма не возвращает.
    /// </summary>
    public sealed class SummonEffect : IEffect
    {
        public UnitStats Stats { get; }

        /// <summary>Призванные действуют сразу (миньоны мага), а не со следующего хода.</summary>
        public bool ActsImmediately { get; }

        public SummonEffect(UnitStats stats, bool actsImmediately)
        {
            Stats = stats ?? throw new System.ArgumentNullException(nameof(stats));
            ActsImmediately = actsImmediately;
        }

        public void Apply(EffectContext context)
        {
            var state = context.Game.State;
            foreach (var cell in context.Cells)
            {
                if (!state.Board.IsEmpty(cell)) continue;
                var unit = state.SpawnUnit(context.Caster, Stats, cell, summoningSick: !ActsImmediately);
                context.Game.Emit(new UnitSpawned(unit.Id, unit.Owner, unit.DefinitionId, unit.Position, unit.Hp, unit.Attack));
            }
        }
    }
}
