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
            int spawned = 0;

            // 1) Клетки области — в порядке формы.
            foreach (var cell in context.Cells)
            {
                if (spawned >= Count) return;
                if (!state.Board.IsInside(cell) || !state.Board.IsEmpty(cell)) continue;
                Spawn(context, cell);
                spawned++;
            }

            // 2) Не хватило — случайные свободные клетки из 8 вокруг призывателя.
            if (spawned >= Count || context.SourceId.IsNone || !state.TryGetUnit(context.SourceId, out var source)) return;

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
                if (spawned >= Count) return;
                Spawn(context, cell);
                spawned++;
            }
        }

        private void Spawn(EffectContext context, GridPos cell)
        {
            var unit = context.Game.State.SpawnUnit(context.Caster, Stats, cell, summoningSick: !ActsImmediately);
            context.Game.Emit(new UnitSpawned(unit.Id, unit.Owner, unit.DefinitionId, unit.Position, unit.Hp, unit.Attack));
        }
    }
}
