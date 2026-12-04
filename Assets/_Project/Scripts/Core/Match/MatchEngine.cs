using System;
using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Auction;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;

namespace Fortuna.Core.Match
{
    public enum MatchPhase
    {
        NotStarted,
        /// <summary>Идёт аукцион раунда: принимаются команды аукциона.</summary>
        Auction,
        /// <summary>Аукцион окончен, ждём BeginBattle (View проигрывает переход).</summary>
        AuctionComplete,
        /// <summary>Идёт бой: принимаются команды боя.</summary>
        Battle,
        /// <summary>Бой окончен, ждём NextRound (View показывает итог или сцену ничьей).</summary>
        RoundComplete,
        Over,
    }

    /// <summary>Счёт и ход матча. Аукцион и бой текущего раунда живут в своих движках.</summary>
    public sealed class MatchState
    {
        private readonly int[] _wins = new int[2];

        public MatchPhase Phase { get; internal set; }

        /// <summary>Номер раунда (1, 2, 3…); переигровка после ничьей номер не меняет.</summary>
        public int RoundNumber { get; internal set; }
        /// <summary>Попытка текущего раунда (1 — первая, дальше — переигровки после ничьих).</summary>
        public int Attempt { get; internal set; }
        public PlayerId FirstPlayer { get; internal set; }

        public PlayerId? Winner { get; internal set; }

        /// <summary>Способности, не попавшие на последний аукцион: гарантированно попадут на следующий.</summary>
        public IReadOnlyList<string> PendingAbilities { get; internal set; } = new string[0];

        /// <summary>Источник зёрен для аукционов и боёв — весь матч детерминирован одним seed.</summary>
        public GameRandom Random { get; }

        /// <summary>Зерно матча (для лога и повтора).</summary>
        public int Seed { get; }

        internal MatchState(int seed)
        {
            Seed = seed;
            Random = new GameRandom(seed);
        }

        public int WinsOf(PlayerId player) => _wins[(int)player];
        internal void AddWin(PlayerId player) => _wins[(int)player]++;
    }

    /// <summary>
    /// Матч до WinsNeeded побед (GDD §1): раунд = аукцион → бой. Перед раундом всё сбрасывается
    /// (новые движки аукциона и боя), первый в раунде чередуется, ничья переигрывает раунд с новым аукционом,
    /// не меняя первого. Команды аукциона и боя идут через матч, поэтому фазы нельзя перепутать.
    /// </summary>
    public sealed class MatchEngine
    {
        public MatchRules Rules { get; }
        public MatchState State { get; }

        /// <summary>Аукцион текущего раунда (null до первого раунда).</summary>
        public AuctionEngine Auction { get; private set; }

        /// <summary>Бой текущего раунда (null до BeginBattle).</summary>
        public GameEngine Battle { get; private set; }

        /// <summary>Каждая пачка событий матча, аукциона и боя — по порядку (для лога партии).</summary>
        public event Action<IReadOnlyList<IGameEvent>> Emitted;

        public MatchEngine(MatchRules rules, int? seed = null)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            Rules.Validate();
            State = new MatchState(seed ?? new Random().Next(1, int.MaxValue));
        }

        /// <summary>Начинает матч: раунд 1, его аукцион.</summary>
        public IReadOnlyList<IGameEvent> Start()
        {
            if (State.Phase != MatchPhase.NotStarted) throw new InvalidOperationException("Match already started.");
            var events = new List<IGameEvent> { new MatchStarted(Rules.WinsNeeded) };
            State.RoundNumber = 1;
            State.Attempt = 1;
            StartRound(events);
            return Emit(events);
        }

        public CommandResult Execute(IAuctionCommand command)
        {
            if (State.Phase != MatchPhase.Auction) return WrongPhase(MatchPhase.Auction);
            var result = Auction.Execute(command);
            if (!result.IsAccepted) return result;
            if (!Auction.State.IsOver) { Emit(result.Events); return result; }

            var events = result.Events.ToList();
            CompleteAuction(events);
            Emit(events);
            return CommandResult.Accepted(events);
        }

        /// <summary>Руки из аукциона идут в бой; первым ходит первый в раунде.</summary>
        public IReadOnlyList<IGameEvent> BeginBattle()
        {
            if (State.Phase != MatchPhase.AuctionComplete) throw new InvalidOperationException($"Cannot begin battle in phase {State.Phase}.");
            Rules.Battle.Experimental = Rules.Experimental; // механики FIXES_v2 действуют и в бою
            Battle = GameEngine.CreateNew(Rules.Battle, NextSeed());
            State.Phase = MatchPhase.Battle;
            var setup = new BattleSetup(State.FirstPlayer, Auction.CardsOf(PlayerId.Left).ToList(), Auction.CardsOf(PlayerId.Right).ToList());
            var events = Battle.StartBattle(setup).ToList();
            CheckBattleOver(events); // на случай вырожденных правил
            return Emit(events);
        }

        public CommandResult Execute(ICommand command)
        {
            if (State.Phase != MatchPhase.Battle) return WrongPhase(MatchPhase.Battle);
            var result = Battle.Execute(command);
            if (!result.IsAccepted) return result;
            if (!Battle.State.IsOver) { Emit(result.Events); return result; }

            var events = result.Events.ToList();
            CheckBattleOver(events);
            Emit(events);
            return CommandResult.Accepted(events);
        }

        /// <summary>Следующий раунд (или переигровка после ничьей): всё сброшено, новый аукцион.</summary>
        public IReadOnlyList<IGameEvent> NextRound()
        {
            if (State.Phase != MatchPhase.RoundComplete) throw new InvalidOperationException($"Cannot start next round in phase {State.Phase}.");
            var events = new List<IGameEvent>();
            StartRound(events);
            return Emit(events);
        }

        private IReadOnlyList<IGameEvent> Emit(IReadOnlyList<IGameEvent> events)
        {
            if (events.Count > 0) Emitted?.Invoke(events);
            return events;
        }

        private void StartRound(List<IGameEvent> events)
        {
            State.FirstPlayer = Rules.FirstInRound(State.RoundNumber);
            Battle = null;
            Auction = AuctionEngine.CreateNew(Rules.Auction, NextSeed(), State.PendingAbilities);
            State.PendingAbilities = Auction.State.ExcludedAbilities;
            State.Phase = MatchPhase.Auction;

            events.Add(new RoundStarted(State.RoundNumber, State.Attempt, State.FirstPlayer));
            events.AddRange(Auction.Start(State.FirstPlayer));
            if (Auction.State.IsOver) CompleteAuction(events); // аукцион без решений (например, у обоих 0 монет)
        }

        private void CompleteAuction(List<IGameEvent> events)
        {
            State.Phase = MatchPhase.AuctionComplete;
            events.Add(new AuctionPhaseCompleted(State.RoundNumber));
        }

        private void CheckBattleOver(List<IGameEvent> events)
        {
            if (!Battle.State.IsOver) return;
            var winner = Battle.State.Winner;
            int round = State.RoundNumber;

            if (winner.HasValue)
            {
                State.AddWin(winner.Value);
                State.RoundNumber++;
                State.Attempt = 1;
            }
            else
            {
                State.Attempt++; // ничья: тот же раунд, тот же первый, новый аукцион
            }

            events.Add(new RoundEnded(round, winner, State.WinsOf(PlayerId.Left), State.WinsOf(PlayerId.Right), Battle.State.EndReason));

            if (winner.HasValue && State.WinsOf(winner.Value) >= Rules.WinsNeeded)
            {
                State.Winner = winner;
                State.Phase = MatchPhase.Over;
                events.Add(new MatchOver(winner.Value, State.WinsOf(PlayerId.Left), State.WinsOf(PlayerId.Right)));
            }
            else
            {
                State.Phase = MatchPhase.RoundComplete;
            }
        }

        private int NextSeed() => State.Random.Next(int.MaxValue - 1) + 1;

        private CommandResult WrongPhase(MatchPhase expected) =>
            CommandResult.Rejected(ValidationResult.Fail(RuleViolation.WrongPhase, $"Expected phase {expected}, match is in {State.Phase}."));
    }
}
