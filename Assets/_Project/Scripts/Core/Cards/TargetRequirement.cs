namespace Fortuna.Core.Cards
{
    public enum TargetKind
    {
        /// <summary>Цель не выбирается: область от клетки призыва или всё поле (Миньон, Маг, Хил по всему полю).</summary>
        None,
        /// <summary>Любая клетка доски, не обязательно с юнитом (способности с формой).</summary>
        Cell,
        /// <summary>Свой юнит или генерал (лечение Хилера при призыве).</summary>
        FriendlyUnit,
    }

    /// <summary>
    /// Что выбирает игрок при розыгрыше. Чистые данные + проверка одной клетки.
    /// Если цель есть, она обязательна. Новый вид цели = значение enum и ветка в Accepts.
    /// </summary>
    public sealed class TargetRequirement
    {
        public static readonly TargetRequirement None = new TargetRequirement(TargetKind.None);
        public static readonly TargetRequirement AnyCell = new TargetRequirement(TargetKind.Cell);
        public static readonly TargetRequirement FriendlyUnit = new TargetRequirement(TargetKind.FriendlyUnit);

        public TargetKind Kind { get; }
        public bool IsRequired => Kind != TargetKind.None;

        public TargetRequirement(TargetKind kind) => Kind = kind;

        public static TargetRequirement Of(TargetKind kind)
        {
            switch (kind)
            {
                case TargetKind.Cell: return AnyCell;
                case TargetKind.FriendlyUnit: return FriendlyUnit;
                default: return None;
            }
        }

        public bool Accepts(GameState state, PlayerId caster, GridPos cell)
        {
            if (!state.Board.IsInside(cell)) return false;
            switch (Kind)
            {
                case TargetKind.Cell:
                    return true;
                case TargetKind.FriendlyUnit:
                {
                    var unit = state.GetUnitAt(cell);
                    return unit != null && unit.IsAlive && unit.Owner == caster;
                }
                default:
                    return false;
            }
        }
    }
}
