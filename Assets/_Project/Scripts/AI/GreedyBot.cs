using Fortuna.Core;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Core.Rules;

namespace Fortuna.AI
{
    /// <summary>
    /// Жадный бот: пробует каждое разрешённое действие на копии движка, оценивает позицию
    /// и делает лучшее, пока оно улучшает оценку; иначе заканчивает ход.
    /// Для хода юнита дополнительно смотрит на шаг вперёд — «подойти и ударить» считается как одно целое.
    /// Ход противника не симулирует, поэтому не подглядывает в его руку и порядок колоды.
    /// </summary>
    public sealed class GreedyBot : IBotStrategy
    {
        private const double MinImprovement = 0.01;
        /// <summary>При равной оценке прямое действие лучше, чем «подойти и потом ударить».</summary>
        private const double LookaheadDiscount = 0.05;
        /// <summary>
        /// Равный размен лучше бездействия: без колоды и добора иначе бой может застыть,
        /// когда ни одной стороне не выгодно бить первой.
        /// </summary>
        private const double AttackTieBreak = 0.02;
        private readonly PositionEvaluator _evaluator;

        public GreedyBot(BotWeights weights = null) => _evaluator = new PositionEvaluator(weights);

        public ICommand ChooseAction(GameEngine engine, PlayerId side)
        {
            var endTurn = new EndTurnCommand(side);
            if (engine.State.IsOver || engine.State.CurrentPlayer != side) return endTurn;

            double best = _evaluator.Evaluate(engine.State, side) + MinImprovement;
            ICommand bestCommand = endTurn;

            foreach (var action in LegalActions.Enumerate(engine))
            {
                // Конец хода не меняет доску — его выбираем, только если ничего не улучшает позицию.
                if (action is EndTurnCommand) continue;

                double score = Score(engine, action, side);
                if (action is AttackCommand) score += AttackTieBreak;
                if (score > best)
                {
                    best = score;
                    bestCommand = action;
                }
            }
            return bestCommand;
        }

        private double Score(GameEngine engine, ICommand action, PlayerId side)
        {
            var sim = engine.CloneForSimulation();
            if (!sim.Execute(action).IsAccepted) return double.MinValue;
            double score = _evaluator.Evaluate(sim.State, side);

            // Ход юнита ценен ещё и атакой, которую он открывает.
            if (action is MoveCommand move && !sim.State.IsOver && sim.State.TryGetUnit(move.UnitId, out var mover))
            {
                foreach (var target in AttackRules.GetAttackableTargets(sim.State, mover))
                {
                    var followUp = sim.CloneForSimulation();
                    if (followUp.Execute(new AttackCommand(side, mover.Id, target.Id)).IsAccepted)
                    {
                        double attackScore = _evaluator.Evaluate(followUp.State, side) - LookaheadDiscount;
                        if (attackScore > score) score = attackScore;
                    }
                }
            }
            return score;
        }
    }
}
