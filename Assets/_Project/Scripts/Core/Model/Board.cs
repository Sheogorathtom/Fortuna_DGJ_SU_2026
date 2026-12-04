using System;
using System.Collections.Generic;

namespace Fortuna.Core
{
    /// <summary>
    /// Сетка занятости: в клетке хранится только UnitId, сами юниты живут в GameState.
    /// Так доску дёшево копировать, и у юнита одна точка правды о его данных.
    /// </summary>
    public sealed class Board
    {
        private readonly UnitId[] _cells;

        public int Width { get; }
        public int Height { get; }

        public Board(int width, int height)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            Width = width;
            Height = height;
            _cells = new UnitId[width * height];
        }

        public bool IsInside(GridPos pos) =>
            pos.Col >= 0 && pos.Col < Width && pos.Row >= 0 && pos.Row < Height;

        public UnitId GetUnitIdAt(GridPos pos) => _cells[IndexOf(pos)];

        public bool IsEmpty(GridPos pos) => GetUnitIdAt(pos).IsNone;

        public IEnumerable<GridPos> AllCells()
        {
            for (int row = 0; row < Height; row++)
            for (int col = 0; col < Width; col++)
                yield return new GridPos(col, row);
        }

        /// <summary>Все клетки доски среди 8 соседей.</summary>
        public IEnumerable<GridPos> NeighborsOf(GridPos pos)
        {
            foreach (var dir in GridPos.Directions8)
            {
                var next = pos + dir;
                if (IsInside(next)) yield return next;
            }
        }

        internal void Place(UnitId id, GridPos pos)
        {
            if (id.IsNone) throw new ArgumentException("Cannot place UnitId.None.", nameof(id));
            int index = IndexOf(pos);
            if (!_cells[index].IsNone) throw new InvalidOperationException($"Cell {pos} is occupied by {_cells[index]}.");
            _cells[index] = id;
        }

        internal void Clear(GridPos pos) => _cells[IndexOf(pos)] = UnitId.None;

        internal void Move(GridPos from, GridPos to)
        {
            var id = GetUnitIdAt(from);
            if (id.IsNone) throw new InvalidOperationException($"No unit at {from}.");
            Place(id, to);
            Clear(from);
        }

        internal Board Clone()
        {
            var copy = new Board(Width, Height);
            Array.Copy(_cells, copy._cells, _cells.Length);
            return copy;
        }

        private int IndexOf(GridPos pos)
        {
            if (!IsInside(pos)) throw new ArgumentOutOfRangeException(nameof(pos), $"{pos} is outside the {Width}x{Height} board.");
            return pos.Row * Width + pos.Col;
        }
    }
}
