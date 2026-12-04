using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Match;

namespace Fortuna.Core.Rules
{
    /// <summary>
    /// Буря и сужение поля (FIXES_v2 Решения §2–§3). Раунд боя = ход обоих игроков; всё срабатывает в конце раунда:
    /// сначала сужение, потом удар Бури. Чистая логика: события для View, случайность только из состояния.
    /// </summary>
    public static class ShrinkRules
    {
        /// <summary>Номер текущего раунда боя (1 — первые два хода).</summary>
        public static int RoundOf(GameState state) => (state.TurnNumber + 1) / 2;

        /// <summary>Раунд, в конце которого произойдёт следующее сужение; null — больше не будет.</summary>
        public static int? NextShrinkRound(GameRules rules, GameState state)
        {
            var ex = rules.Experimental;
            if (!ex.Shrink) return null;
            int done = state.Board.MinCol;
            if (done >= ex.ShrinkCount || state.Board.ColumnCount < 3) return null;
            return done == 0 ? ex.ShrinkRound1 : ex.ShrinkRound2;
        }

        /// <summary>Урон Бури в конце данного раунда; 0 — Бури ещё нет.</summary>
        public static int StormDamage(GameRules rules, int round)
        {
            var ex = rules.Experimental;
            if (!ex.Storm || round < ex.StormStartRound) return 0;
            return ex.StormFirstDamage + (round - ex.StormStartRound) * ex.StormDamageStep;
        }

        // ---------- Сужение ----------

        public static void Shrink(GameContext context)
        {
            var state = context.State;
            var board = state.Board;
            var ex = context.Rules.Experimental;
            int left = board.MinCol, right = board.MaxCol;

            var onEdge = state.Units.Where(u => u.Position.Col == left || u.Position.Col == right).ToList();
            var ordered = onEdge.Where(u => u.IsGeneral).Concat(onEdge.Where(u => !u.IsGeneral)).ToList();

            // Фаза A: урон/гибель. Генерал может погибнуть — тогда решает HP до удара.
            if (ex.ShrinkMode != ShrinkMode.Shift && ordered.Count > 0)
            {
                BeginTieBreak(state);
                foreach (var unit in ordered)
                {
                    if (ex.ShrinkMode == ShrinkMode.Damage) DamageRules.Deal(context, unit, ex.ShrinkDamage, UnitId.None);
                    else if (!unit.IsGeneral) DamageRules.Deal(context, unit, unit.Hp, UnitId.None);
                }
                StateChecks.Run(context);
                EndTieBreak(state);
                if (state.IsOver) return;
            }

            // Фаза B: выжившие уходят с исчезающих клеток; сначала генералы.
            foreach (var unit in ordered)
            {
                if (!unit.IsAlive || !state.TryGetUnit(unit.Id, out _)) continue;
                Relocate(context, unit, left, right);
            }

            board.ShrinkColumns();
            context.Emit(new BoardShrunk(board.MinCol, board.MaxCol));
            StateChecks.Run(context);
        }

        private static void Relocate(GameContext context, Unit unit, int left, int right)
        {
            var state = context.State;
            var board = state.Board;

            var free = board.AllCells().Where(c => c.Col != left && c.Col != right && board.IsEmpty(c)).ToList();
            if (free.Count > 0)
            {
                Move(context, unit, PickNearest(state, unit.Position, free, left, right));
                return;
            }

            if (!unit.IsGeneral)
            {
                Kill(context, unit);
                return;
            }

            // Свободных клеток нет: генерал занимает клетку ближайшего юнита (свой или чужой), тот гибнет.
            var victims = board.AllCells().Where(c => c.Col != left && c.Col != right && !board.IsEmpty(c)
                                                      && !state.GetUnitAt(c).IsGeneral).ToList();
            if (victims.Count == 0) return; // вырожденный случай: переместиться некуда
            var cell = PickNearest(state, unit.Position, victims, left, right);
            Kill(context, state.GetUnitAt(cell));
            Move(context, unit, cell);
        }

        private static void Move(GameContext context, Unit unit, GridPos to)
        {
            var from = unit.Position;
            context.State.MoveUnit(unit, to);
            context.Emit(new UnitRelocated(unit.Id, from, to));
        }

        /// <summary>Мгновенная гибель (клетка нужна сразу): урон на весь запас HP, затем удаление с доски.</summary>
        private static void Kill(GameContext context, Unit unit)
        {
            DamageRules.Deal(context, unit, unit.Hp, UnitId.None);
            context.State.RemoveUnit(unit);
            context.Emit(new UnitDied(unit.Id, unit.Owner, unit.Position, unit.IsGeneral));
        }

        /// <summary>
        /// Ближайшая клетка: шаги короля; при равенстве — ближе к центру будущей доски; дальше — случайно через зерно.
        /// Зерно тратится только при реальном равенстве, поэтому Classic не меняется.
        /// </summary>
        private static GridPos PickNearest(GameState state, GridPos from, List<GridPos> candidates, int left, int right)
        {
            double centerCol = (left + 1 + right - 1) / 2.0;
            double centerRow = (state.Board.Height - 1) / 2.0;
            int Dist(GridPos c) => System.Math.Max(System.Math.Abs(c.Col - from.Col), System.Math.Abs(c.Row - from.Row));
            double Center(GridPos c) => (c.Col - centerCol) * (c.Col - centerCol) + (c.Row - centerRow) * (c.Row - centerRow);

            int bestDist = candidates.Min(Dist);
            var best = candidates.Where(c => Dist(c) == bestDist).ToList();
            double bestCenter = best.Min(Center);
            best = best.Where(c => System.Math.Abs(Center(c) - bestCenter) < 1e-9).OrderBy(c => c.Row).ThenBy(c => c.Col).ToList();
            return best.Count == 1 ? best[0] : best[state.Random.Next(best.Count)];
        }

        // ---------- Буря ----------

        public static void Storm(GameContext context, int round)
        {
            var state = context.State;
            int damage = StormDamage(context.Rules, round);
            if (damage <= 0) return;

            context.Emit(new StormHit(round, damage));
            BeginTieBreak(state);
            foreach (var player in new[] { PlayerId.Left, PlayerId.Right })
            {
                var general = state.GetGeneral(player);
                if (general != null) DamageRules.Deal(context, general, damage, UnitId.None);
            }
            StateChecks.Run(context);
            EndTieBreak(state);
        }

        // ---------- Общее ----------

        private static void BeginTieBreak(GameState state)
        {
            state.HasTieBreak = true;
            state.TieBreakLeftHp = state.GetGeneral(PlayerId.Left)?.Hp ?? 0;
            state.TieBreakRightHp = state.GetGeneral(PlayerId.Right)?.Hp ?? 0;
        }

        private static void EndTieBreak(GameState state) => state.HasTieBreak = false;
    }
}
