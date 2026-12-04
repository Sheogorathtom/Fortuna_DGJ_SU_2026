using System;
using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;

namespace Fortuna.Core.Auction
{
    /// <summary>Настройки аукциона раунда сверх правил: тайные лоты, разведчик, бонусные монеты (FIXES_v2).</summary>
    public sealed class AuctionSetup
    {
        public int SecretLotCount;
        public PlayerId? Scout;
        public int LeftBonusCoins;
        public int RightBonusCoins;
    }

    /// <summary>Что нужно команде аукциона: состояние, правила и журнал событий.</summary>
    public sealed class AuctionContext
    {
        private readonly List<IGameEvent> _events;

        public AuctionState State { get; }
        public AuctionRules Rules { get; }

        internal AuctionContext(AuctionState state, AuctionRules rules, List<IGameEvent> events)
        {
            State = state;
            Rules = rules;
            _events = events;
        }

        public void Emit(IGameEvent gameEvent) => _events.Add(gameEvent);
    }

    /// <summary>
    /// Точка входа в правила аукциона (GDD §2). Принимает PlaceBid / Pass, проверяет, выполняет, возвращает события.
    /// Лоты, по которым решать нечего (лимит соперника, у обоих 0 монет), разрешаются сами,
    /// поэтому после любой команды аукцион либо ждёт чьего-то решения, либо окончен.
    /// </summary>
    public sealed class AuctionEngine
    {
        public AuctionState State { get; }
        public AuctionRules Rules { get; }

        public AuctionEngine(AuctionState state, AuctionRules rules)
        {
            State = state ?? throw new ArgumentNullException(nameof(state));
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        /// <summary>Новый аукцион: монеты, колода из 14 карт. Затем вызвать Start().</summary>
        /// <param name="guaranteedAbilities">Способности, не попавшие на прошлый аукцион.</param>
        public static AuctionEngine CreateNew(AuctionRules rules, int? seed = null, IEnumerable<string> guaranteedAbilities = null, AuctionSetup setup = null)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            rules.Validate();
            var random = new GameRandom(seed ?? new Random().Next(1, int.MaxValue));
            var deck = AuctionDeckBuilder.Build(rules, random, guaranteedAbilities);
            var state = new AuctionState(rules.Mode, rules.StartingCoins, deck.Cards, deck.ExcludedAbilities, random);
            if (setup != null)
            {
                state.Get(PlayerId.Left).Coins += setup.LeftBonusCoins;
                state.Get(PlayerId.Right).Coins += setup.RightBonusCoins;
                state.Scout = setup.Scout;
                if (setup.SecretLotCount > 0)
                {
                    // Номера лотов выбираются случайно, но только когда тайные лоты включены — Classic не тратит зерно.
                    var numbers = Enumerable.Range(1, deck.Cards.Count).ToList();
                    random.Shuffle(numbers);
                    state.SetSecretLots(numbers.Take(Math.Min(setup.SecretLotCount, numbers.Count)));
                }
            }
            return new AuctionEngine(state, rules);
        }

        /// <summary>Аукцион с заданной колодой (тесты, реплеи).</summary>
        public static AuctionEngine CreateWithDeck(AuctionRules rules, IEnumerable<string> deck, int seed = 1)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            rules.Validate();
            var cards = deck.ToList();
            var excluded = rules.AbilityPool.Where(a => !cards.Contains(a)).ToList();
            return new AuctionEngine(new AuctionState(rules.Mode, rules.StartingCoins, cards, excluded, new GameRandom(seed)), rules);
        }

        /// <summary>Открывает первый лот. Первым открывает firstOpener (раунд 1 — игрок, 2 — бот, 3 — игрок).</summary>
        public IReadOnlyList<IGameEvent> Start(PlayerId firstOpener)
        {
            if (State.IsStarted) throw new InvalidOperationException("Auction already started.");
            var events = new List<IGameEvent>();
            var context = new AuctionContext(State, Rules, events);

            State.IsStarted = true;
            context.Emit(new AuctionStarted(State.Mode, State.Deck.Count, Rules.StartingCoins, firstOpener, State.Get(PlayerId.Left).Coins, State.Get(PlayerId.Right).Coins));
            AuctionFlow.OpenNextLot(context, firstOpener);
            return events;
        }

        public ValidationResult Validate(IAuctionCommand command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            return command.Validate(new AuctionContext(State, Rules, new List<IGameEvent>()));
        }

        /// <summary>Проверяет и выполняет команду. Отклонённая команда состояние не меняет.</summary>
        public CommandResult Execute(IAuctionCommand command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            var events = new List<IGameEvent>();
            var context = new AuctionContext(State, Rules, events);

            var validation = command.Validate(context);
            if (!validation.IsValid) return CommandResult.Rejected(validation);

            command.Execute(context);
            return CommandResult.Accepted(events);
        }

        /// <summary>Руки для боя: карты в порядке выигрыша.</summary>
        public IReadOnlyList<string> CardsOf(PlayerId player) => State.Get(player).Cards;

        public AuctionEngine CloneForSimulation() => new AuctionEngine(State.Clone(), Rules);
    }

    /// <summary>
    /// Переход между лотами и все «особые ситуации» GDD §2 в одном месте.
    /// Свободный и ограниченный режим различаются только лимитом: 7 карт всего или лимит типа (юниты / способности).
    /// </summary>
    public static class AuctionFlow
    {
        /// <summary>Может ли участник ещё получить эту карту (не набрал 7 карт и, в ограниченном режиме, лимит её типа).</summary>
        public static bool CanReceive(AuctionState state, AuctionRules rules, PlayerId player, string cardId)
        {
            var cards = state.Get(player).Cards;
            if (cards.Count >= rules.CardsPerPlayer) return false;
            if (state.Mode != AuctionMode.Restricted) return true;

            bool isUnit = rules.IsUnit(cardId);
            int sameType = cards.Count(c => rules.IsUnit(c) == isUnit);
            return sameType < (isUnit ? rules.UnitsPerPlayer : rules.AbilitiesPerPlayer);
        }

        /// <summary>
        /// Открывает лоты, пока по одному из них не понадобится решение участника, или до конца аукциона.
        /// Каждый следующий лот открывает другой участник.
        /// </summary>
        internal static void OpenNextLot(AuctionContext context, PlayerId opener)
        {
            var state = context.State;
            var rules = context.Rules;

            while (true)
            {
                ClearLot(state);
                if (state.Deck.Count == 0 || BothFull(state, rules))
                {
                    End(context);
                    return;
                }

                state.LotNumber++;
                state.CurrentLot = state.DrawLot();
                state.LotOpener = opener;
                context.Emit(new LotOpened(state.LotNumber, state.CurrentLot, opener, state.Deck.Count, state.IsSecret(state.LotNumber)));

                var other = opener.Opponent();
                bool openerCan = CanReceive(state, rules, opener, state.CurrentLot);
                bool otherCan = CanReceive(state, rules, other, state.CurrentLot);

                if (openerCan != otherCan)
                {
                    // Один набрал лимит — карту бесплатно получает соперник.
                    Award(context, openerCan ? opener : other, 0, AwardReason.OpponentAtLimit);
                }
                else if (!openerCan)
                {
                    // Карту не может взять никто: при корректных правилах (Validate) не случается.
                    throw new InvalidOperationException($"Nobody can receive '{state.CurrentLot}'.");
                }
                else
                {
                    // «0 монет» = не хватает даже на минимальную ставку (при MinOpeningBid = 1 это ровно 0).
                    bool openerHasCoins = state.Get(opener).Coins >= rules.MinOpeningBid;
                    bool otherHasCoins = state.Get(other).Coins >= rules.MinOpeningBid;

                    if (!openerHasCoins && !otherHasCoins)
                    {
                        // У обоих 0 монет — раздача по очереди: карту получает тот, чья очередь открывать.
                        Award(context, opener, 0, AwardReason.NoCoins);
                    }
                    else if (!openerHasCoins || !otherHasCoins)
                    {
                        // У одного 0 монет — участник с монетами решает: взять бесплатно или пас (пас разрешён первым ходом).
                        state.LotMode = LotMode.FreeChoice;
                        state.ToAct = openerHasCoins ? opener : other;
                        return;
                    }
                    else
                    {
                        state.LotMode = LotMode.Bidding;
                        state.ToAct = opener;
                        return;
                    }
                }

                opener = other;
            }
        }

        /// <summary>Карта текущего лота уходит победителю; затем следующий лот открывает другой участник.</summary>
        internal static void AwardAndContinue(AuctionContext context, PlayerId winner, int price, AwardReason reason)
        {
            var nextOpener = context.State.LotOpener.Opponent();
            Award(context, winner, price, reason);
            OpenNextLot(context, nextOpener);
        }

        private static void Award(AuctionContext context, PlayerId winner, int price, AwardReason reason)
        {
            var state = context.State;
            var participant = state.Get(winner);
            participant.Coins -= price;
            participant.AddCard(state.CurrentLot);
            context.Emit(new LotAwarded(state.LotNumber, state.CurrentLot, winner, price, reason, participant.Coins, participant.Cards.Count));
        }

        private static bool BothFull(AuctionState state, AuctionRules rules) =>
            state.Get(PlayerId.Left).Cards.Count >= rules.CardsPerPlayer &&
            state.Get(PlayerId.Right).Cards.Count >= rules.CardsPerPlayer;

        private static void ClearLot(AuctionState state)
        {
            state.CurrentLot = null;
            state.LotMode = LotMode.None;
            state.CurrentBid = 0;
            state.HighBidder = null;
        }

        private static void End(AuctionContext context)
        {
            var state = context.State;
            state.IsOver = true;
            var left = state.Get(PlayerId.Left);
            var right = state.Get(PlayerId.Right);
            context.Emit(new AuctionEnded(left.Cards.ToList(), right.Cards.ToList(), left.Coins, right.Coins));
        }
    }
}
