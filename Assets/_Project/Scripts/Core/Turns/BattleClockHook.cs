using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Rules;

namespace Fortuna.Core.Turns
{
    /// <summary>
    /// Конец раунда боя (ходы обоих сыграны): сужение поля, предупреждение о следующем, затем удар Бури.
    /// Все механики выключены — хук ничего не делает.
    /// </summary>
    public sealed class BattleClockHook : ITurnEndHook
    {
        public void OnTurnEnd(GameContext context, PlayerId player)
        {
            var state = context.State;
            var ex = context.Rules.Experimental;
            if (!ex.Storm && !ex.Shrink) return;
            if (state.TurnNumber % 2 != 0) return; // раунд заканчивается ходом второго игрока

            int round = state.TurnNumber / 2;

            var due = ShrinkRules.NextShrinkRound(context.Rules, state);
            if (due.HasValue && round >= due.Value)
            {
                ShrinkRules.Shrink(context);
                if (state.IsOver) return;
            }

            var next = ShrinkRules.NextShrinkRound(context.Rules, state);
            if (next.HasValue && next.Value == round + 1)
                context.Emit(new ShrinkWarning(state.Board.MinCol, state.Board.MaxCol));

            ShrinkRules.Storm(context, round);
        }
    }
}
