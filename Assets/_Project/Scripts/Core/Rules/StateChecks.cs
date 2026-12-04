using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;

namespace Fortuna.Core.Rules
{
    /// <summary>
    /// Проверки состояния после каждого действия: убрать юнитов с 0 HP и проверить конец матча.
    /// Вызывается движком после каждой команды и системой ходов после каждого хука,
    /// поэтому любой новый источник урона получает смерть и победу «бесплатно».
    /// </summary>
    public static class StateChecks
    {
        public static void Run(GameContext context)
        {
            var state = context.State;
            if (state.IsOver) return;

            RemoveDeadUnits(context);
            CheckVictory(context);
        }

        private static void RemoveDeadUnits(GameContext context)
        {
            var state = context.State;
            List<Unit> dead = state.Units.Where(u => !u.IsAlive).ToList();
            foreach (var unit in dead)
            {
                state.RemoveUnit(unit);
                context.Emit(new UnitDied(unit.Id, unit.Owner, unit.Position, unit.IsGeneral));
            }
        }

        private static void CheckVictory(GameContext context)
        {
            var state = context.State;

            // До расстановки генералов (матч не начат) проверять нечего.
            if (state.GetPlayer(PlayerId.Left).GeneralId.IsNone || state.GetPlayer(PlayerId.Right).GeneralId.IsNone) return;

            bool leftAlive = IsGeneralAlive(state, PlayerId.Left);
            bool rightAlive = IsGeneralAlive(state, PlayerId.Right);
            if (leftAlive && rightAlive) return;

            PlayerId? winner = leftAlive ? PlayerId.Left : rightAlive ? PlayerId.Right : (PlayerId?)null;
            // Оба погибли от Бури/сужения: побеждает тот, у кого перед ударом было больше HP; поровну — ничья.
            if (winner == null && state.HasTieBreak && state.TieBreakLeftHp != state.TieBreakRightHp)
                winner = state.TieBreakLeftHp > state.TieBreakRightHp ? PlayerId.Left : PlayerId.Right;
            End(context, winner, BattleEndReason.GeneralKilled);
        }

        /// <summary>Лимит ходов исчерпан: побеждает генерал с большим HP, поровну — ничья.</summary>
        public static void EndByTurnLimit(GameContext context)
        {
            var state = context.State;
            if (state.IsOver) return;
            int left = state.GetGeneral(PlayerId.Left)?.Hp ?? 0;
            int right = state.GetGeneral(PlayerId.Right)?.Hp ?? 0;
            End(context, left > right ? PlayerId.Left : right > left ? PlayerId.Right : (PlayerId?)null, BattleEndReason.TurnLimit);
        }

        private static void End(GameContext context, PlayerId? winner, BattleEndReason reason)
        {
            var state = context.State;
            state.IsOver = true;
            state.Winner = winner;
            state.EndReason = reason;
            context.Emit(new GameOver(winner, reason));
        }

        private static bool IsGeneralAlive(GameState state, PlayerId player)
        {
            var general = state.GetGeneral(player);
            return general != null && general.IsAlive;
        }
    }
}
