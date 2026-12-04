using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Rules;

namespace Fortuna.Core.Engine
{
    /// <summary>
    /// Все разрешённые прямо сейчас команды текущего игрока. Строится из тех же правил
    /// (MovementRules, AttackRules, SummonRules, TargetingRules) и дополнительно проверяется движком,
    /// поэтому список всегда совпадает с тем, что примет Execute. Нужен боту, подсказкам UI и отладке.
    /// </summary>
    public static class LegalActions
    {
        public static List<ICommand> Enumerate(GameEngine engine)
        {
            var state = engine.State;
            var rules = engine.Rules;
            var result = new List<ICommand>();
            if (state.IsOver || state.TurnNumber == 0) return result;

            var me = state.CurrentPlayer;

            foreach (var unit in state.Units.Where(u => u.Owner == me).ToList())
            {
                if (unit.CanMove)
                    foreach (var cell in MovementRules.GetReachableCells(state, rules, unit).Keys)
                        result.Add(new MoveCommand(me, unit.Id, cell));

                if (unit.CanAttack)
                    foreach (var target in AttackRules.GetAttackableTargets(state, unit))
                        result.Add(new AttackCommand(me, unit.Id, target.Id));
            }

            var player = state.GetPlayer(me);
            foreach (var card in player.Hand)
            {
                var definition = card.Definition;
                if (!player.CanAfford(definition.ManaCost)) continue;

                var targets = TargetOptions(state, definition.Target);
                if (definition.Kind == CardKind.Unit)
                {
                    foreach (var cell in SummonRules.GetSummonCells(state, me))
                    foreach (var target in targets)
                        result.Add(PlayCardCommand.Summon(me, card.Id, cell, target));
                }
                else
                {
                    foreach (var target in targets)
                        result.Add(PlayCardCommand.Cast(me, card.Id, target));
                }
            }

            if (player.ReplacesUsedThisTurn < rules.ReplacesPerTurn)
                foreach (var card in player.Hand)
                    result.Add(new ReplaceCommand(me, card.Id));

            result.Add(new EndTurnCommand(me));

            return result.Where(command => engine.Validate(command).IsValid).ToList();
        }

        /// <summary>Варианты цели: «без цели» (если разрешено) и все подходящие юниты.</summary>
        private static List<UnitId> TargetOptions(GameState state, TargetRequirement requirement)
        {
            var options = new List<UnitId>();
            if (requirement.Mode != TargetMode.Required) options.Add(UnitId.None);
            if (requirement.Mode != TargetMode.None)
                options.AddRange(TargetingRules.GetValidTargets(state, requirement).Select(u => u.Id));
            return options;
        }
    }
}
