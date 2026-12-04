using System;
using System.Collections.Generic;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Rules;

namespace Fortuna.Core.Turns
{
    /// <summary>Шаг, выполняемый в начале хода игрока (мана, сброс юнитов).</summary>
    public interface ITurnStartHook
    {
        void OnTurnStart(GameContext context, PlayerId player);
    }

    /// <summary>Шаг, выполняемый в конце хода игрока.</summary>
    public interface ITurnEndHook
    {
        void OnTurnEnd(GameContext context, PlayerId player);
    }

    /// <summary>
    /// Смена ходов. Сама знает только порядок; всё, что происходит на границе хода, — в хуках.
    /// Новая механика начала/конца хода = новый класс-хук, TurnSystem не меняется.
    /// </summary>
    public sealed class TurnSystem
    {
        private readonly IReadOnlyList<ITurnStartHook> _startHooks;
        private readonly IReadOnlyList<ITurnEndHook> _endHooks;

        public TurnSystem(IEnumerable<ITurnStartHook> startHooks, IEnumerable<ITurnEndHook> endHooks)
        {
            _startHooks = new List<ITurnStartHook>(startHooks ?? throw new ArgumentNullException(nameof(startHooks)));
            _endHooks = new List<ITurnEndHook>(endHooks ?? throw new ArgumentNullException(nameof(endHooks)));
        }

        /// <summary>
        /// Стандартный набор хуков: сброс юнитов, мана и добор руки в начале хода, снятие стана в конце.
        /// Последний хук конца хода — лимит ходов (если задан в правилах).
        /// </summary>
        public static TurnSystem CreateDefault() => new TurnSystem(
            new ITurnStartHook[] { new RefreshUnitsHook(), new ManaRefillHook(), new DrawHandHook() },
            new ITurnEndHook[] { new StunExpiryHook(), new BattleClockHook(), new TurnLimitHook() });

        public void StartTurn(GameContext context, PlayerId player)
        {
            var state = context.State;
            state.CurrentPlayer = player;
            state.TurnNumber++;
            state.GetPlayer(player).TurnsStarted++;

            context.Emit(new TurnStarted(player, state.TurnNumber));

            foreach (var hook in _startHooks)
            {
                if (state.IsOver) return;
                hook.OnTurnStart(context, player);
                StateChecks.Run(context); // хук мог изменить юнитов
            }
        }

        public void EndTurn(GameContext context)
        {
            var state = context.State;
            var player = state.CurrentPlayer;

            foreach (var hook in _endHooks)
            {
                if (state.IsOver) break;
                hook.OnTurnEnd(context, player);
                StateChecks.Run(context);
            }

            context.Emit(new TurnEnded(player));

            if (!state.IsOver) StartTurn(context, player.Opponent());
        }
    }
}
