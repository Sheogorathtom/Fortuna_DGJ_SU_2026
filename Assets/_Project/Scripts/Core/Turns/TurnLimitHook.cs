using Fortuna.Core.Engine;
using Fortuna.Core.Rules;

namespace Fortuna.Core.Turns
{
    /// <summary>
    /// Лимит ходов боя (GameRules.TurnLimit, 0 — без лимита). Когда закончился последний ход лимита,
    /// бой окончен: побеждает генерал с большим HP, поровну — ничья.
    /// </summary>
    public sealed class TurnLimitHook : ITurnEndHook
    {
        public void OnTurnEnd(GameContext context, PlayerId player)
        {
            int limit = context.Rules.TurnLimit;
            if (limit > 0 && context.State.TurnNumber >= limit) StateChecks.EndByTurnLimit(context);
        }
    }
}
