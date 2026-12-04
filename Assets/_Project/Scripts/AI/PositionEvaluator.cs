using Fortuna.Core;
using Fortuna.Core.Match;
using Fortuna.Core.Rules;

namespace Fortuna.AI
{
    /// <summary>Число «насколько позиция хороша для side». Чистая функция от GameState.</summary>
    public sealed class PositionEvaluator
    {
        private readonly BotWeights _w;

        public PositionEvaluator(BotWeights weights = null) => _w = weights ?? new BotWeights();

        /// <summary>
        /// rules — правила боя; нужны, чтобы видеть Бурю и сужение поля (без них оценка как раньше).
        /// Оценка читает только открытое состояние, скрытой информации у неё нет.
        /// </summary>
        public double Evaluate(GameState state, PlayerId side, GameRules rules = null)
        {
            if (state.IsOver)
            {
                if (state.Winner == null) return _w.Draw;
                return state.Winner == side ? _w.Win : -_w.Win;
            }

            var myGeneral = state.GetGeneral(side);
            var enemyGeneral = state.GetGeneral(side.Opponent());
            if (myGeneral == null || enemyGeneral == null) return 0; // до StartBattle
            double? storm = rules != null ? StormOutcome(state, rules, side, myGeneral, enemyGeneral) : null;
            if (storm.HasValue) return storm.Value;

            double score = (myGeneral.Hp - enemyGeneral.Hp) * _w.GeneralHp;
            score -= ApproachCost(myGeneral.Position, enemyGeneral.Position) * _w.GeneralDistanceToEnemyGeneral;

            foreach (var unit in state.Units)
            {
                bool mine = unit.Owner == side;
                double sign = mine ? 1 : -1;
                var target = mine ? enemyGeneral : myGeneral;

                if (rules != null) score -= sign * DoomedPenalty(state, rules, unit);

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
        /// Буря ближе всего к концу раунда: если удар убьёт генерала(ов), исход известен заранее —
        /// один погиб, проиграл; оба — побеждает тот, у кого больше HP (поровну — ничья).
        /// Удар после чужого хода (нечётный ход раунда) считаем с оговоркой: соперник ещё может вылечить или ударить.
        /// </summary>
        private double? StormOutcome(GameState state, GameRules rules, PlayerId side, Unit mine, Unit enemy)
        {
            int damage = ShrinkRules.StormDamage(rules, ShrinkRules.RoundOf(state));
            if (damage <= 0) return null;
            bool iDie = mine.Hp <= damage, enemyDies = enemy.Hp <= damage;
            if (!iDie && !enemyDies) return null;

            double result;
            if (iDie && enemyDies) result = mine.Hp > enemy.Hp ? _w.Win : mine.Hp < enemy.Hp ? -_w.Win : _w.Draw;
            else result = iDie ? -_w.Win : _w.Win;

            bool lastTurnOfRound = state.TurnNumber % 2 == 0;
            return lastTurnOfRound ? result : result * _w.StormUncertainty;
        }

        /// <summary>Потеря ценности юнитом на клетке, которая исчезнет в конце этого (или следующего) раунда.</summary>
        private double DoomedPenalty(GameState state, GameRules rules, Unit unit)
        {
            var ex = rules.Experimental;
            var due = ShrinkRules.NextShrinkRound(rules, state);
            if (!due.HasValue) return 0;
            int round = ShrinkRules.RoundOf(state);
            double urgency = due.Value <= round ? 1.0 : due.Value == round + 1 ? 0.5 : 0.0;
            if (urgency == 0.0 || (unit.Position.Col != state.Board.MinCol && unit.Position.Col != state.Board.MaxCol)) return 0;

            double value = unit.IsGeneral ? 0 : unit.Attack * _w.UnitAttack + unit.Hp * _w.UnitHp + _w.UnitPresence;
            double loss;
            switch (ex.ShrinkMode)
            {
                case ShrinkMode.Damage:
                    loss = unit.IsGeneral
                        ? ex.ShrinkDamage * _w.GeneralHp
                        : (ex.ShrinkDamage >= unit.Hp ? value : ex.ShrinkDamage * _w.UnitHp);
                    break;
                case ShrinkMode.Death:
                    loss = unit.IsGeneral ? _w.ShrinkShift : value;
                    break;
                default:
                    loss = _w.ShrinkShift;
                    break;
            }
            return loss * _w.DoomedCell * urgency;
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
