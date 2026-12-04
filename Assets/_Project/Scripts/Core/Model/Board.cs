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

        /// <summary>Первая и последняя живые колонки (сужение поля убирает крайние). Width/Height — исходный размер.</summary>
        public int MinCol { get; private set; }
        public int MaxCol { get; private set; }

        /// <summary>Сколько колонок сейчас на доске.</summary>
        public int ColumnCount => MaxCol - MinCol + 1;

        public Board(int width, int height)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            Width = width;
            Height = height;
            MinCol = 0;
            MaxCol = width - 1;
            _cells = new UnitId[width * height];
        }

        public bool IsInside(GridPos pos) =>
            pos.Col >= MinCol && pos.Col <= MaxCol && pos.Row >= 0 && pos.Row < Height;

        public UnitId GetUnitIdAt(GridPos pos) => _cells[IndexOf(pos)];

        public bool IsEmpty(GridPos pos) => GetUnitIdAt(pos).IsNone;

        public IEnumerable<GridPos> AllCells()
        {
            for (int row = 0; row < Height; row++)
            for (int col = MinCol; col <= MaxCol; col++)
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
            copy.MinCol = MinCol;
            copy.MaxCol = MaxCol;
            return copy;
        }

        /// <summary>Убирает обе крайние колонки. Клетки в них должны быть уже свободны.</summary>
        internal void ShrinkColumns()
        {
            if (ColumnCount < 3) throw new InvalidOperationException("Board is too narrow to shrink.");
            for (int row = 0; row < Height; row++)
                if (!_cells[row * Width + MinCol].IsNone || !_cells[row * Width + MaxCol].IsNone)
                    throw new InvalidOperationException("Edge columns must be empty before shrinking.");
            MinCol++;
            MaxCol--;
        }

        private int IndexOf(GridPos pos)
        {
            if (!IsInside(pos)) throw new ArgumentOutOfRangeException(nameof(pos), $"{pos} is outside the {Width}x{Height} board.");
            return pos.Row * Width + pos.Col;
        }
    }
}
