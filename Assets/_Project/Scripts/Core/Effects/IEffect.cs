using System.Collections.Generic;
using Fortuna.Core.Engine;

namespace Fortuna.Core.Effects
{
    /// <summary>
    /// Что делает карта с клетками области (их вернула форма карты — IAreaShape).
    /// Новый эффект — один класс с этим интерфейсом. Эффект меняет состояние только через общие правила
    /// (DamageRules, HealRules, StunRules); смерти и победу потом обрабатывает StateChecks.
    /// </summary>
    public interface IEffect
    {
        void Apply(EffectContext context);
    }

    /// <summary>Кто применяет эффект и к каким клеткам.</summary>
    public sealed class EffectContext
    {
        public GameContext Game { get; }
        public PlayerId Caster { get; }

        /// <summary>Юнит-источник (призванный Хилер или Маг) или UnitId.None для способностей.</summary>
        public UnitId SourceId { get; }

        /// <summary>Клетки области.</summary>
        public IReadOnlyList<GridPos> Cells { get; }

        public EffectContext(GameContext game, PlayerId caster, UnitId sourceId, IReadOnlyList<GridPos> cells)
        {
            Game = game;
            Caster = caster;
            SourceId = sourceId;
            Cells = cells;
        }

        /// <summary>Живые юниты в области (снимок на момент вызова) — свои и чужие, включая генералов.</summary>
        public List<Unit> UnitsInArea()
        {
            var units = new List<Unit>();
            foreach (var cell in Cells)
            {
                var unit = Game.State.GetUnitAt(cell);
                if (unit != null && unit.IsAlive) units.Add(unit);
            }
            return units;
        }
    }
}
