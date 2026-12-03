using System.Collections.Generic;
using Fortuna.Core.Events;
using Fortuna.Core.Turns;

namespace Fortuna.Core.Engine
{
    /// <summary>
    /// Всё, что нужно команде во время проверки и выполнения: состояние, правила, системы
    /// и журнал событий текущей команды. Новые системы (колода, эффекты) добавляются сюда.
    /// </summary>
    public sealed class GameContext
    {
        private readonly List<IGameEvent> _events;

        public GameState State { get; }
        public GameRules Rules { get; }
        public TurnSystem Turns { get; }

        internal GameContext(GameState state, GameRules rules, TurnSystem turns, List<IGameEvent> events)
        {
            State = state;
            Rules = rules;
            Turns = turns;
            _events = events;
        }

        public void Emit(IGameEvent gameEvent) => _events.Add(gameEvent);
    }
}
