using System.Collections.Generic;

namespace Fortuna.Core.Shapes
{
    /// <summary>Одна клетка — якорь.</summary>
    public sealed class PointShape : IAreaShape
    {
        public int VariantCount => 1;
        public bool UsesAnchor => true;

        public List<GridPos> GetCells(Board board, GridPos anchor, int variant) =>
            board.IsInside(anchor) ? new List<GridPos> { anchor } : new List<GridPos>();
    }

    /// <summary>Горизонталь: весь ряд якоря от края до края.</summary>
    public sealed class RowShape : IAreaShape
    {
        public int VariantCount => 1;
        public bool UsesAnchor => true;

        public List<GridPos> GetCells(Board board, GridPos anchor, int variant)
        {
            var cells = new List<GridPos>();
            if (!board.IsInside(anchor)) return cells;
            for (int col = board.MinCol; col <= board.MaxCol; col++) cells.Add(new GridPos(col, anchor.Row));
            return cells;
        }
    }

    /// <summary>Вертикаль: весь столбец якоря от края до края.</summary>
    public sealed class ColumnShape : IAreaShape
    {
        public int VariantCount => 1;
        public bool UsesAnchor => true;

        public List<GridPos> GetCells(Board board, GridPos anchor, int variant)
        {
            var cells = new List<GridPos>();
            if (!board.IsInside(anchor)) return cells;
            for (int row = 0; row < board.Height; row++) cells.Add(new GridPos(anchor.Col, row));
            return cells;
        }
    }

    /// <summary>
    /// Диагональ через якорь до краёв доски. Одна из двух на выбор (не крест):
    /// вариант 0 — «/» (вправо-вверх), вариант 1 — «\» (вправо-вниз).
    /// </summary>
    public sealed class DiagonalShape : IAreaShape
    {
        public const int Rising = 0;
        public const int Falling = 1;

        public int VariantCount => 2;
        public bool UsesAnchor => true;

        public List<GridPos> GetCells(Board board, GridPos anchor, int variant)
        {
            var cells = new List<GridPos>();
            if (!board.IsInside(anchor)) return cells;

            var step = variant == Falling ? new GridPos(1, -1) : new GridPos(1, 1);
            var back = new GridPos(-step.Col, -step.Row);

            var start = anchor;
            while (board.IsInside(start + back)) start = start + back;
            for (var cell = start; board.IsInside(cell); cell = cell + step) cells.Add(cell);
            return cells;
        }
    }

    /// <summary>Квадрат вокруг якоря: при радиусе 1 — «3×3» (якорь и 8 клеток вокруг), обрезается краем доски.</summary>
    public sealed class SquareShape : IAreaShape
    {
        public int Radius { get; }

        public SquareShape(int radius = 1) => Radius = radius < 0 ? 0 : radius;

        public int VariantCount => 1;
        public bool UsesAnchor => true;

        public List<GridPos> GetCells(Board board, GridPos anchor, int variant)
        {
            var cells = new List<GridPos>();
            if (!board.IsInside(anchor)) return cells;
            for (int row = anchor.Row - Radius; row <= anchor.Row + Radius; row++)
            for (int col = anchor.Col - Radius; col <= anchor.Col + Radius; col++)
            {
                var cell = new GridPos(col, row);
                if (board.IsInside(cell)) cells.Add(cell);
            }
            return cells;
        }
    }

    /// <summary>Крест без центра: клетки сверху, снизу, слева и справа от якоря (призыв миньонов мага).</summary>
    public sealed class CrossShape : IAreaShape
    {
        private static readonly GridPos[] Offsets = { new GridPos(0, 1), new GridPos(0, -1), new GridPos(-1, 0), new GridPos(1, 0) };

        public int VariantCount => 1;
        public bool UsesAnchor => true;

        public List<GridPos> GetCells(Board board, GridPos anchor, int variant)
        {
            var cells = new List<GridPos>();
            foreach (var offset in Offsets)
            {
                var cell = anchor + offset;
                if (board.IsInside(cell)) cells.Add(cell);
            }
            return cells;
        }
    }

    /// <summary>Всё поле. Якорь не нужен.</summary>
    public sealed class WholeBoardShape : IAreaShape
    {
        public int VariantCount => 1;
        public bool UsesAnchor => false;

        public List<GridPos> GetCells(Board board, GridPos anchor, int variant) => new List<GridPos>(board.AllCells());
    }
}
