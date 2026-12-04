using System.Collections.Generic;

namespace Fortuna.Core.Rules
{
    /// <summary>Куда можно призвать юнита: свободная клетка из 8 вокруг своего генерала или любого своего юнита.</summary>
    public static class SummonRules
    {
        public static bool IsValidSummonCell(GameState state, PlayerId player, GridPos cell)
        {
            var board = state.Board;
            if (!board.IsInside(cell) || !board.IsEmpty(cell)) return false;

            foreach (var neighbor in board.NeighborsOf(cell))
            {
                var unit = state.GetUnitAt(neighbor);
                if (unit != null && unit.Owner == player) return true;
            }
            return false;
        }

        public static List<GridPos> GetSummonCells(GameState state, PlayerId player)
        {
            var cells = new List<GridPos>();
            foreach (var cell in state.Board.AllCells())
                if (IsValidSummonCell(state, player, cell)) cells.Add(cell);
            return cells;
        }
    }
}
