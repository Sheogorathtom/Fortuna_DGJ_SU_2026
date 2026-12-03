namespace Fortuna.Core.Cards
{
    public enum TargetMode
    {
        /// <summary>Цели нет (Взрыв, обычный миньон).</summary>
        None,
        /// <summary>Цель можно выбрать или пропустить (лечение хилера).</summary>
        Optional,
        /// <summary>Без цели карту не сыграть (Удар).</summary>
        Required,
    }

    public enum TargetFilter
    {
        AnyUnit,
        NonGeneralUnit,
    }

    /// <summary>Какую цель принимает карта. Чистые данные: проверку делает TargetingRules.</summary>
    public sealed class TargetRequirement
    {
        public static readonly TargetRequirement None = new TargetRequirement(TargetMode.None, TargetFilter.AnyUnit);

        public TargetMode Mode { get; }
        public TargetFilter Filter { get; }

        public TargetRequirement(TargetMode mode, TargetFilter filter)
        {
            Mode = mode;
            Filter = filter;
        }

        public static TargetRequirement Required(TargetFilter filter) => new TargetRequirement(TargetMode.Required, filter);
        public static TargetRequirement Optional(TargetFilter filter) => new TargetRequirement(TargetMode.Optional, filter);

        public bool Accepts(Unit unit)
        {
            if (unit == null || !unit.IsAlive) return false;
            switch (Filter)
            {
                case TargetFilter.AnyUnit: return true;
                case TargetFilter.NonGeneralUnit: return !unit.IsGeneral;
                default: return false;
            }
        }
    }
}
