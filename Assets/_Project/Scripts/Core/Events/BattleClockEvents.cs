namespace Fortuna.Core.Events
{
    /// <summary>Крайние колонки исчезнут в конце этого раунда боя (подсветка за раунд, FIXES_v2 §3).</summary>
    public sealed class ShrinkWarning : IGameEvent
    {
        public int LeftColumn { get; }
        public int RightColumn { get; }

        public ShrinkWarning(int leftColumn, int rightColumn)
        {
            LeftColumn = leftColumn;
            RightColumn = rightColumn;
        }

        public override string ToString() => $"ShrinkWarning cols {LeftColumn} and {RightColumn}";
    }

    /// <summary>Юнит с исчезающей клетки перешёл на другую (сдвиг при сужении).</summary>
    public sealed class UnitRelocated : IGameEvent
    {
        public UnitId UnitId { get; }
        public GridPos From { get; }
        public GridPos To { get; }

        public UnitRelocated(UnitId unitId, GridPos from, GridPos to)
        {
            UnitId = unitId;
            From = from;
            To = to;
        }

        public override string ToString() => $"UnitRelocated {UnitId} {From} -> {To}";
    }

    /// <summary>Поле сузилось: теперь живы колонки MinCol..MaxCol.</summary>
    public sealed class BoardShrunk : IGameEvent
    {
        public int MinCol { get; }
        public int MaxCol { get; }

        public BoardShrunk(int minCol, int maxCol)
        {
            MinCol = minCol;
            MaxCol = maxCol;
        }

        public override string ToString() => $"BoardShrunk cols {MinCol}..{MaxCol}";
    }

    /// <summary>Удар Бури в конце раунда боя: оба генерала получают Damage (сам урон — событиями UnitDamaged).</summary>
    public sealed class StormHit : IGameEvent
    {
        public int Round { get; }
        public int Damage { get; }

        public StormHit(int round, int damage)
        {
            Round = round;
            Damage = damage;
        }

        public override string ToString() => $"StormHit round {Round} dmg {Damage}";
    }
}
