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
            score -= myGeneral.Position.ChebyshevDistanceTo(enemyGeneral.Position) * _w.GeneralDistanceToEnemyGeneral;

            foreach (var unit in state.Units)
            {
                bool mine = unit.Owner == side;
                double sign = mine ? 1 : -1;
                var target = mine ? enemyGeneral : myGeneral;

                if (!unit.IsGeneral)
                {
                    score += sign * (unit.Attack * _w.UnitAttack + unit.Hp * _w.UnitHp + _w.UnitPresence);
                    score -= sign * unit.Position.ChebyshevDistanceTo(target.Position) * _w.DistanceToEnemyGeneral;
                }

                // Угроза: юнит дойдёт и ударит генерала противника на следующем ходу (грубо, по Чебышёву).
                if (unit.Position.ChebyshevDistanceTo(target.Position) <= unit.MoveRange + 1)
                    score += sign * unit.Attack * _w.ThreatOnGeneral;
            }

            return score;
        }
    }
}
