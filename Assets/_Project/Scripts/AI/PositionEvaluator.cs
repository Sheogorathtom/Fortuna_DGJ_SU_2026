using Fortuna.Core;

namespace Fortuna.AI
{
    /// <summary>Число «насколько позиция хороша для side». Чистая функция от GameState.</summary>
    public sealed class PositionEvaluator
    {
        private readonly BotWeights _w;

        public PositionEvaluator(BotWeights weights = null) => _w = weights ?? new BotWeights();

        public double Evaluate(GameState state, PlayerId side)
        {
            if (state.IsOver)
            {
                if (state.Winner == null) return _w.Draw;
                return state.Winner == side ? _w.Win : -_w.Win;
            }

            var myGeneral = state.GetGeneral(side);
            var enemyGeneral = state.GetGeneral(side.Opponent());
            if (myGeneral == null || enemyGeneral == null) return 0; // до StartBattle
            double score = (myGeneral.Hp - enemyGeneral.Hp) * _w.GeneralHp;
            score -= ApproachCost(myGeneral.Position, enemyGeneral.Position) * _w.GeneralDistanceToEnemyGeneral;

            foreach (var unit in state.Units)
            {
                bool mine = unit.Owner == side;
                double sign = mine ? 1 : -1;
                var target = mine ? enemyGeneral : myGeneral;

                if (!unit.IsGeneral)
                {
                    score += sign * (unit.Attack * _w.UnitAttack + unit.Hp * _w.UnitHp + _w.UnitPresence);
                    score -= sign * ApproachCost(unit.Position, target.Position) * _w.DistanceToEnemyGeneral;
                }

                // Оглушённый теряет ходы: его атака на это время не в счёт.
                score -= sign * unit.StunnedTurns * unit.Attack * _w.StunnedAttackPerTurn;

                // Угроза: юнит дойдёт и ударит генерала противника на следующем ходу (грубо, без учёта препятствий).
                // Оглушённый на следующем ходу не ударит.
                if (!unit.IsStunned && ApproachCost(unit.Position, target.Position) <= unit.MoveRange)
                    score += sign * unit.Attack * _w.ThreatOnGeneral;
            }

            return score;
        }

        /// <summary>
        /// Сколько очков движения нужно, чтобы встать вплотную (8 соседей) к цели, без учёта препятствий.
        /// Диагональ стоит 2, то есть как два прямых шага, поэтому это манхэттенское расстояние до квадрата 3×3 вокруг цели.
        /// По Чебышёву клетки «через одну по диагонали» и «через одну по прямой» равны, хотя до первой на шаг дальше —
        /// из-за этого бот застывал, не видя выгоды подойти.
        /// </summary>
        private static int ApproachCost(GridPos from, GridPos target)
        {
            int dx = System.Math.Abs(from.Col - target.Col);
            int dy = System.Math.Abs(from.Row - target.Row);
            return System.Math.Max(0, dx - 1) + System.Math.Max(0, dy - 1);
        }
    }
}
