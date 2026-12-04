using Fortuna.Core.Engine;
using Fortuna.Core.Events;

namespace Fortuna.Core.Rules
{
    /// <summary>
    /// Единая точка оглушения. Оглушённый не ходит и не атакует свои следующие ходы, но отвечает на атаку.
    /// Счётчик — сколько ещё своих ходов юнит пропускает; уменьшается в конце хода владельца (StunExpiryHook).
    /// Свой юнит, оглушённый в свой ход, теряет остаток этого хода и весь следующий (уточнение пользователя),
    /// поэтому к длительности добавляется текущий ход. Повторный стан не складывается — берётся большее.
    /// </summary>
    public static class StunRules
    {
        public static void Stun(GameContext context, Unit target, int turns, UnitId sourceId)
        {
            if (turns <= 0 || !target.IsAlive) return;
            if (target.IsGeneral && context.Rules.Experimental.StunSparesGenerals) return;

            int duration = turns + (target.Owner == context.State.CurrentPlayer ? 1 : 0);
            if (duration <= target.StunnedTurns) return;

            target.StunnedTurns = duration;
            context.Emit(new UnitStunned(target.Id, sourceId, duration));
        }
    }
}
