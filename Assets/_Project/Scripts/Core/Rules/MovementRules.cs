using System.Collections.Generic;

namespace Fortuna.Core.Rules
{
    /// <summary>Путь движения: клетки по порядку без стартовой и суммарная цена.</summary>
    public sealed class MovePath
    {
        public IReadOnlyList<GridPos> Steps { get; }
        public int Cost { get; }
        public GridPos Destination => Steps[Steps.Count - 1];

        public MovePath(IReadOnlyList<GridPos> steps, int cost)
        {
            Steps = steps;
            Cost = cost;
        }
    }

    /// <summary>
    /// Куда может дойти юнит. Дейкстра по 8 направлениям: ортогональный шаг стоит
    /// GameRules.OrthogonalStepCost, диагональный — DiagonalStepCost. Сквозь клетки с юнитами
    /// проходить можно только если это разрешено правилами; закончить ход можно только в пустой клетке.
    /// Чистая функция: состояние не меняет, поэтому её же использует UI (подсветка) и бот.
    /// </summary>
    public static class MovementRules
    {
        public static IReadOnlyDictionary<GridPos, MovePath> GetReachableCells(GameState state, GameRules rules, Unit unit)
        {
            var board = state.Board;
            var start = unit.Position;
            var range = unit.MoveRange;

            var cost = new Dictionary<GridPos, int> { [start] = 0 };
            var parent = new Dictionary<GridPos, GridPos>();
            var frontier = new List<GridPos> { start };

            while (frontier.Count > 0)
            {
                var current = PopCheapest(frontier, cost);

                foreach (var dir in GridPos.Directions8)
                {
                    var next = current + dir;
                    if (!board.IsInside(next)) continue;

                    int nextCost = cost[current] + rules.GetStepCost(dir);
                    if (nextCost > range) continue;
                    if (!CanEnter(state, rules, unit, next)) continue;
                    if (cost.TryGetValue(next, out var known) && known <= nextCost) continue;

                    cost[next] = nextCost;
                    parent[next] = current;
                    if (!frontier.Contains(next)) frontier.Add(next);
                }
            }

            var result = new Dictionary<GridPos, MovePath>();
            foreach (var pair in cost)
            {
                var cell = pair.Key;
                if (cell == start || !board.IsEmpty(cell)) continue;
                result.Add(cell, new MovePath(BuildSteps(parent, start, cell), pair.Value));
            }
            return result;
        }

        /// <summary>Путь до клетки или null, если она недостижима или занята.</summary>
        public static MovePath FindPath(GameState state, GameRules rules, Unit unit, GridPos target) =>
            GetReachableCells(state, rules, unit).TryGetValue(target, out var path) ? path : null;

        private static bool CanEnter(GameState state, GameRules rules, Unit mover, GridPos cell)
        {
            var occupant = state.GetUnitAt(cell);
            if (occupant == null) return true;
            return occupant.Owner == mover.Owner ? rules.CanPassThroughAllies : rules.CanPassThroughEnemies;
        }

        private static GridPos PopCheapest(List<GridPos> frontier, Dictionary<GridPos, int> cost)
        {
            // Доска 45 клеток: линейный поиск проще и быстрее кучи. Первый при равной цене — детерминизм.
            int bestIndex = 0;
            for (int i = 1; i < frontier.Count; i++)
                if (cost[frontier[i]] < cost[frontier[bestIndex]]) bestIndex = i;

            var best = frontier[bestIndex];
            frontier.RemoveAt(bestIndex);
            return best;
        }

        private static List<GridPos> BuildSteps(Dictionary<GridPos, GridPos> parent, GridPos start, GridPos end)
        {
            var steps = new List<GridPos>();
            for (var cell = end; cell != start; cell = parent[cell]) steps.Add(cell);
            steps.Reverse();
            return steps;
        }
    }
}
