using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Core.Rules;

namespace Fortuna.Core.Interaction
{
    /// <summary>
    /// Атака в один клик (FIXES_v2 §4): юнит сам подходит и бьёт. Если цель уже рядом — просто удар.
    /// Подходит по самому дешёвому пути к свободной клетке рядом с целью (при равенстве — по порядку рядов и колонок,
    /// чтобы результат был одинаков). Правила не меняет: это те же MoveCommand и AttackCommand.
    /// </summary>
    public static class AttackPlanner
    {
        /// <summary>Команды «подойти и ударить»; null — так ударить нельзя.</summary>
        public static IReadOnlyList<ICommand> Plan(GameEngine engine, PlayerId side, UnitId attackerId, UnitId targetId)
        {
            var state = engine.State;
            if (!state.TryGetUnit(attackerId, out var attacker) || !state.TryGetUnit(targetId, out var target)) return null;
            if (attacker.Owner != side || target.Owner == side || !attacker.CanAttack || state.CurrentPlayer != side) return null;

            if (AttackRules.IsInRange(attacker, target))
                return new ICommand[] { new AttackCommand(side, attackerId, targetId) };

            if (!attacker.CanMove) return null;
            var best = MovementRules.GetReachableCells(state, engine.Rules, attacker)
                .Where(p => p.Key.IsAdjacentTo(target.Position))
                .OrderBy(p => p.Value.Cost).ThenBy(p => p.Key.Row).ThenBy(p => p.Key.Col)
                .Select(p => (KeyValuePair<GridPos, MovePath>?)p)
                .FirstOrDefault();
            if (!best.HasValue) return null;

            return new ICommand[] { new MoveCommand(side, attackerId, best.Value.Key), new AttackCommand(side, attackerId, targetId) };
        }
    }
}
