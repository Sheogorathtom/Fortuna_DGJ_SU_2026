using System;
using System.Collections.Generic;
using Fortuna.Core.Commands;
using Fortuna.Core.Events;
using Fortuna.Core.Rules;
using Fortuna.Core.Turns;

namespace Fortuna.Core.Engine
{
    /// <summary>
    /// Точка входа в правила: принимает команды, проверяет, выполняет и возвращает события.
    /// Никакого состояния кроме GameState не хранит, поэтому копия для бота — это просто новый движок над State.Clone().
    /// </summary>
    public sealed class GameEngine
    {
        private readonly TurnSystem _turns;

        public GameState State { get; }
        public GameRules Rules { get; }

        public GameEngine(GameState state, GameRules rules, TurnSystem turns = null)
        {
            State = state ?? throw new ArgumentNullException(nameof(state));
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _turns = turns ?? TurnSystem.CreateDefault();
        }

        /// <summary>Новый бой: пустая доска нужного размера. Затем вызвать StartBattle().</summary>
        /// <param name="seed">Зерно случайности; null — случайное. Одинаковое зерно → одинаковая партия.</param>
        public static GameEngine CreateNew(GameRules rules, int? seed = null, TurnSystem turns = null)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            rules.Validate();
            int actualSeed = seed ?? new Random().Next(1, int.MaxValue);
            return new GameEngine(new GameState(rules.BoardWidth, rules.BoardHeight, actualSeed), rules, turns);
        }

        /// <summary>
        /// Расставляет генералов, выдаёт руки из BattleSetup (все карты доступны сразу) и начинает первый ход.
        /// События — для начальной отрисовки.
        /// </summary>
        public IReadOnlyList<IGameEvent> StartBattle(BattleSetup setup)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));
            if (State.TurnNumber != 0) throw new InvalidOperationException("Battle already started.");
            foreach (PlayerId player in new[] { PlayerId.Left, PlayerId.Right })
                foreach (var cardId in setup.HandOf(player))
                    if (!Rules.Cards.TryGet(cardId, out _))
                        throw new InvalidOperationException($"Card '{cardId}' in {player}'s hand is missing from the catalog.");

            var events = new List<IGameEvent>();
            var context = CreateContext(events);
            State.FirstPlayer = setup.FirstPlayer;

            foreach (PlayerId player in new[] { PlayerId.Left, PlayerId.Right })
            {
                var general = State.SpawnUnit(player, Rules.GeneralStats, Rules.GetGeneralStart(player), summoningSick: false);
                int bonusHp = Rules.BonusGeneralHp[(int)player];
                if (bonusHp > 0) { general.MaxHp += bonusHp; general.Hp += bonusHp; } // Крепость: к максимуму и текущему HP
                State.GetPlayer(player).AbilityDiscount = Rules.AbilityDiscount[(int)player];
                context.Emit(new UnitSpawned(general.Id, player, general.DefinitionId, general.Position, general.Hp, general.Attack));
            }

            // Купленные карты — колода стороны; на руки — HandSize случайных из неё.
            foreach (var player in new[] { setup.FirstPlayer, setup.FirstPlayer.Opponent() })
            {
                var deck = State.GetPlayer(player).DeckCards;
                foreach (var cardId in setup.HandOf(player))
                    deck.Add(State.CreateCard(Rules.Cards.Get(cardId)));
                HandRules.FillHand(context, player);
            }

            _turns.StartTurn(context, setup.FirstPlayer);
            return events;
        }

        public ValidationResult Validate(ICommand command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            return command.Validate(CreateContext(new List<IGameEvent>()));
        }

        /// <summary>Проверяет и выполняет команду. Отклонённая команда состояние не меняет.</summary>
        public CommandResult Execute(ICommand command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));

            var events = new List<IGameEvent>();
            var context = CreateContext(events);

            var validation = command.Validate(context);
            if (!validation.IsValid) return CommandResult.Rejected(validation);

            command.Execute(context);
            StateChecks.Run(context);
            return CommandResult.Accepted(events);
        }

        /// <summary>Независимая копия для симуляции (бот «пробует» ходы, не трогая настоящий матч).</summary>
        public GameEngine CloneForSimulation() => new GameEngine(State.Clone(), Rules, _turns);

        private GameContext CreateContext(List<IGameEvent> events) => new GameContext(State, Rules, _turns, events);
    }
}
