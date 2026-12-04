using System.Collections.Generic;

namespace Fortuna.Core.Interaction
{
    /// <summary>
    /// Внешний контур набора клеток (итерация 2, §2.1): соседние клетки сливаются в одну область,
    /// контур идёт по краям клеток без щелей. Чистая геометрия на целых координатах — тестируется без Unity.
    /// Угол (c, r) — левый нижний угол клетки (c, r); клетка (c, r) занимает углы (c..c+1, r..r+1).
    /// Каждая петля — замкнутая ломаная против часовой стрелки (область слева), только точки поворота.
    /// Отверстия внутри области дают отдельные петли. Клетки, касающиеся только углом, — разные петли.
    /// </summary>
    public static class RegionOutline
    {
        public static List<List<GridPos>> Build(IEnumerable<GridPos> cells)
        {
            var set = new HashSet<GridPos>(cells);
            // Направленные рёбра по границе: область слева от направления.
            var outgoing = new Dictionary<GridPos, List<GridPos>>();
            int edgeCount = 0;

            void AddEdge(GridPos from, GridPos to)
            {
                if (!outgoing.TryGetValue(from, out var list)) outgoing[from] = list = new List<GridPos>(2);
                list.Add(to);
                edgeCount++;
            }

            foreach (var cell in set)
            {
                int c = cell.Col, r = cell.Row;
                if (!set.Contains(new GridPos(c, r - 1))) AddEdge(new GridPos(c, r), new GridPos(c + 1, r));             // низ →
                if (!set.Contains(new GridPos(c + 1, r))) AddEdge(new GridPos(c + 1, r), new GridPos(c + 1, r + 1));     // право ↑
                if (!set.Contains(new GridPos(c, r + 1))) AddEdge(new GridPos(c + 1, r + 1), new GridPos(c, r + 1));     // верх ←
                if (!set.Contains(new GridPos(c - 1, r))) AddEdge(new GridPos(c, r + 1), new GridPos(c, r));             // лево ↓
            }

            var loops = new List<List<GridPos>>();
            while (edgeCount > 0)
            {
                // Детерминированный старт: самый нижний-левый угол с исходящим ребром.
                GridPos start = default;
                bool found = false;
                foreach (var pair in outgoing)
                {
                    if (pair.Value.Count == 0) continue;
                    if (!found || Less(pair.Key, start)) { start = pair.Key; found = true; }
                }

                var points = new List<GridPos> { start };
                var current = start;
                GridPos? direction = null;
                while (true)
                {
                    var next = TakeNext(outgoing[current], current, direction);
                    edgeCount--;
                    direction = next - current;
                    current = next;
                    if (current == start) break;
                    points.Add(current);
                }
                loops.Add(Simplify(points));
            }
            return loops;
        }

        /// <summary>
        /// В «щипке» (две клетки касаются углом) из угла выходят два ребра: берём левый поворот,
        /// чтобы каждая клетка осталась в своей петле.
        /// </summary>
        private static GridPos TakeNext(List<GridPos> options, GridPos from, GridPos? direction)
        {
            int best = 0;
            if (options.Count > 1 && direction.HasValue)
            {
                int bestScore = int.MinValue;
                for (int i = 0; i < options.Count; i++)
                {
                    var d = options[i] - from;
                    var dir = direction.Value;
                    int cross = dir.Col * d.Row - dir.Row * d.Col; // >0 — поворот налево
                    int dot = dir.Col * d.Col + dir.Row * d.Row;
                    int score = cross > 0 ? 2 : dot > 0 ? 1 : 0;
                    if (score > bestScore) { bestScore = score; best = i; }
                }
            }
            var result = options[best];
            options.RemoveAt(best);
            return result;
        }

        /// <summary>Убрать точки на прямых участках: остаются только углы поворота.</summary>
        private static List<GridPos> Simplify(List<GridPos> points)
        {
            var result = new List<GridPos>();
            int n = points.Count;
            for (int i = 0; i < n; i++)
            {
                var prev = points[(i - 1 + n) % n];
                var cur = points[i];
                var next = points[(i + 1) % n];
                var a = cur - prev;
                var b = next - cur;
                if (a.Col * b.Row - a.Row * b.Col != 0) result.Add(cur);
            }
            return result;
        }

        private static bool Less(GridPos a, GridPos b) => a.Row < b.Row || (a.Row == b.Row && a.Col < b.Col);
    }
}
