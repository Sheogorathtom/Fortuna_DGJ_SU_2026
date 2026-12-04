using System.Collections.Generic;

namespace Fortuna.Core.Rules
{
    /// <summary>
    /// Кого можно атаковать. Только ближний бой: любая из 8 соседних клеток.
    /// Чистые функции — для проверки команды, подсветки целей в UI и бота.
    /// </summary>
    public static class AttackRules
    {
        public static bool IsInRange(Unit attacker, Unit target) =>
            attacker.Position.IsAdjacentTo(target.Position);

        public static bool IsEnemy(Unit attacker, Unit target) => attacker.Owner != target.Owner;

        /// <summary>Враги, которых юнит может атаковать прямо сейчас (пусто, если атаковать он не может).</summary>
        public static List<Unit> GetAttackableTargets(GameState state, Unit attacker)
        {
            var targets = new List<Unit>();
            if (!attacker.CanAttack) return targets;

            foreach (var cell in state.Board.NeighborsOf(attacker.Position))
            {
                var unit = state.GetUnitAt(cell);
                if (unit != null && IsEnemy(attacker, unit)) targets.Add(unit);
            }
            return targets;
        }
    }
}
