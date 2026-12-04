using System;

namespace Fortuna.Core
{
    /// <summary>Стабильный идентификатор юнита: одинаков в состоянии, его копии (для бота) и во View.</summary>
    public readonly struct UnitId : IEquatable<UnitId>, IComparable<UnitId>
    {
        public static readonly UnitId None = new UnitId(0);

        public readonly int Value;

        public UnitId(int value) => Value = value;

        public bool IsNone => Value == 0;

        public bool Equals(UnitId other) => Value == other.Value;
        public int CompareTo(UnitId other) => Value.CompareTo(other.Value);
        public override bool Equals(object obj) => obj is UnitId other && Equals(other);
        public override int GetHashCode() => Value;
        public static bool operator ==(UnitId a, UnitId b) => a.Value == b.Value;
        public static bool operator !=(UnitId a, UnitId b) => a.Value != b.Value;
        public override string ToString() => IsNone ? "Unit#none" : $"Unit#{Value}";
    }
}
