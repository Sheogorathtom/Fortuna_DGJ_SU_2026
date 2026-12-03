using System;
using System.Collections.Generic;

namespace Fortuna.Core
{
    /// <summary>Клетка доски. Col — колонка (0..Width-1, слева направо), Row — ряд (0..Height-1, снизу вверх).</summary>
    public readonly struct GridPos : IEquatable<GridPos>
    {
        public readonly int Col;
        public readonly int Row;

        public GridPos(int col, int row)
        {
            Col = col;
            Row = row;
        }

        /// <summary>8 направлений: сначала ортогональные, затем диагональные (порядок влияет на выбор пути при равной цене).</summary>
        public static readonly IReadOnlyList<GridPos> Directions8 = new[]
        {
            new GridPos(1, 0), new GridPos(-1, 0), new GridPos(0, 1), new GridPos(0, -1),
            new GridPos(1, 1), new GridPos(1, -1), new GridPos(-1, 1), new GridPos(-1, -1),
        };

        public bool IsDiagonalStep => Col != 0 && Row != 0;

        /// <summary>Расстояние «по королю»: сколько шагов в 8 направлениях без учёта цены.</summary>
        public int ChebyshevDistanceTo(GridPos other) =>
            Math.Max(Math.Abs(Col - other.Col), Math.Abs(Row - other.Row));

        /// <summary>Одна из 8 соседних клеток.</summary>
        public bool IsAdjacentTo(GridPos other) => ChebyshevDistanceTo(other) == 1;

        public static GridPos operator +(GridPos a, GridPos b) => new GridPos(a.Col + b.Col, a.Row + b.Row);
        public static GridPos operator -(GridPos a, GridPos b) => new GridPos(a.Col - b.Col, a.Row - b.Row);
        public static bool operator ==(GridPos a, GridPos b) => a.Equals(b);
        public static bool operator !=(GridPos a, GridPos b) => !a.Equals(b);

        public bool Equals(GridPos other) => Col == other.Col && Row == other.Row;
        public override bool Equals(object obj) => obj is GridPos other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Col, Row);
        public override string ToString() => $"({Col},{Row})";
    }
}
