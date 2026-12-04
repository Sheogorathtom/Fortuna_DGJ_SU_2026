using System.Collections.Generic;
using Fortuna.Core.Events;

namespace Fortuna.Core.Effects
{
    /// <summary>
    /// Призыв юнитов заклинателя (Маг: миньоны). Сначала занимаются свободные клетки области
    /// (у мага — «плюс»: сверху, снизу, слева, справа). Если клетка области занята или за краем,
    /// миньон появляется на случайной другой свободной клетке из 8 вокруг призывателя (итерация 2, баг 1.2).
    /// Всего не больше Count; если свободных клеток вокруг меньше — столько, сколько помещается.
    /// </summary>
    public sealed class SummonEffect : IEffect
    {
        public UnitStats Stats { get; }

        /// <summary>Призванные действуют сразу (миньоны мага), а не со следующего хода.</summary>
        public bool ActsImmediately { get; }

        /// <summary>Сколько юнитов призвать максимум.</summary>
        public int Count { get; }

        public SummonEffect(UnitStats stats, bool actsImmediately, int count = 4)
        {
            Stats = stats ?? throw new System.ArgumentNullException(nameof(stats));
            if (count < 1) throw new System.ArgumentOutOfRangeException(nameof(count), "Count must be >= 1.");
            ActsImmediately = actsImmediately;
            Count = count;
        }

        public void Apply(EffectContext context)
        {
            var state = context.Game.State;
            var ex = context.Game.Rules.Experimental;
            int count = ActsImmediately && ex.MageFewerMinions ? ex.MageMinionCount : Count;
            bool crossOnly = ActsImmediately && ex.MageCrossOnly;
            bool waits = ActsImmediately && ex.MinionsWait;
            int spawned = 0;

            // 1) Свободные клетки области. Свободных больше, чем нужно (миньонов меньше 4) — случайные из них.
            var areaFree = new List<GridPos>();
            foreach (var cell in context.Cells)
                if (state.Board.IsInside(cell) && state.Board.IsEmpty(cell)) areaFree.Add(cell);
            if (areaFree.Count > count)
            {
                state.Random.Shuffle(areaFree);
                areaFree.RemoveRange(count, areaFree.Count - count);
            }
            foreach (var cell in areaFree)
            {
                Spawn(context, cell, waits);
                spawned++;
            }

            // 2) Не хватило — случайные свободные клетки из 8 вокруг призывателя (при «только крест» — нет).
            if (crossOnly || spawned >= count || context.SourceId.IsNone || !state.TryGetUnit(context.SourceId, out var source)) return;

            var free = new List<GridPos>();
            for (int dc = -1; dc <= 1; dc++)
            for (int dr = -1; dr <= 1; dr++)
            {
                if (dc == 0 && dr == 0) continue;
                var cell = new GridPos(source.Position.Col + dc, source.Position.Row + dr);
                if (state.Board.IsInside(cell) && state.Board.IsEmpty(cell)) free.Add(cell);
            }
            state.Random.Shuffle(free);

            foreach (var cell in free)
            {
                if (spawned >= count) return;
                Spawn(context, cell, waits);
                spawned++;
            }
        }

        private void Spawn(EffectContext context, GridPos cell, bool waits)
        {
            var unit = context.Game.State.SpawnUnit(context.Caster, Stats, cell, summoningSick: !ActsImmediately || waits);
            context.Game.Emit(new UnitSpawned(unit.Id, unit.Owner, unit.DefinitionId, unit.Position, unit.Hp, unit.Attack));
        }
    }
}
