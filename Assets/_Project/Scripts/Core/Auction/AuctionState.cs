using System.Collections.Generic;
using System.Linq;

namespace Fortuna.Core.Auction
{
    /// <summary>Что сейчас решается по лоту.</summary>
    public enum LotMode
    {
        /// <summary>Лота нет (аукцион не начат или окончен).</summary>
        None,
        /// <summary>Обычные торги: открывающий ставит минимум 1, дальше повышение или пас.</summary>
        Bidding,
        /// <summary>У соперника 0 монет: участник с монетами берёт карту бесплатно (ставка 0) или пасует — тогда карта уходит безденежному.</summary>
        FreeChoice,
    }

    /// <summary>Монеты и выигранные карты одного участника.</summary>
    public sealed class AuctionParticipant
    {
        private readonly List<string> _cards;

        public PlayerId Id { get; }
        public int Coins { get; internal set; }
        public IReadOnlyList<string> Cards => _cards;

        internal AuctionParticipant(PlayerId id, int coins, IEnumerable<string> cards = null)
        {
            Id = id;
            Coins = coins;
            _cards = cards != null ? new List<string>(cards) : new List<string>();
        }

        internal void AddCard(string cardId) => _cards.Add(cardId);

        internal AuctionParticipant Clone() => new AuctionParticipant(Id, Coins, _cards);
    }

    /// <summary>
    /// Полное состояние аукциона. Только данные; правила — в AuctionEngine и командах.
    /// Колода скрыта от участников (View её не показывает), текущий лот открыт обоим.
    /// Clone() глубокий — на копии бот пробует ставки.
    /// </summary>
    public sealed class AuctionState
    {
        private readonly AuctionParticipant[] _participants;
        private readonly List<string> _deck;

        public AuctionMode Mode { get; }
        public GameRandom Random { get; }

        /// <summary>Нераскрытые карты, верхняя — первая.</summary>
        public IReadOnlyList<string> Deck => _deck;

        /// <summary>Способности пула, не попавшие на этот аукцион (гарантированно попадут на следующий).</summary>
        public IReadOnlyList<string> ExcludedAbilities { get; }

        public bool IsStarted { get; internal set; }
        public bool IsOver { get; internal set; }

        /// <summary>Номер текущего лота (1 — первый).</summary>
        public int LotNumber { get; internal set; }
        public string CurrentLot { get; internal set; }
        public PlayerId LotOpener { get; internal set; }
        public LotMode LotMode { get; internal set; }

        /// <summary>Текущая ставка (0 — ставок ещё нет).</summary>
        public int CurrentBid { get; internal set; }
        public PlayerId? HighBidder { get; internal set; }

        /// <summary>Чьё решение сейчас ждём.</summary>
        public PlayerId ToAct { get; internal set; }

        internal AuctionState(AuctionMode mode, int startingCoins, IEnumerable<string> deck, IEnumerable<string> excludedAbilities, GameRandom random)
        {
            Mode = mode;
            Random = random;
            _deck = new List<string>(deck);
            ExcludedAbilities = excludedAbilities.ToList();
            _participants = new[]
            {
                new AuctionParticipant(PlayerId.Left, startingCoins),
                new AuctionParticipant(PlayerId.Right, startingCoins),
            };
        }

        private AuctionState(AuctionState source)
        {
            Mode = source.Mode;
            Random = source.Random.Clone();
            _deck = new List<string>(source._deck);
            ExcludedAbilities = source.ExcludedAbilities;
            _participants = new[] { source._participants[0].Clone(), source._participants[1].Clone() };
            IsStarted = source.IsStarted;
            IsOver = source.IsOver;
            LotNumber = source.LotNumber;
            CurrentLot = source.CurrentLot;
            LotOpener = source.LotOpener;
            LotMode = source.LotMode;
            CurrentBid = source.CurrentBid;
            HighBidder = source.HighBidder;
            ToAct = source.ToAct;
        }

        public AuctionParticipant Get(PlayerId id) => _participants[(int)id];

        /// <summary>Решение по лоту ждёт этого участника.</summary>
        public bool IsWaitingFor(PlayerId id) => IsStarted && !IsOver && LotMode != LotMode.None && ToAct == id;

        internal string DrawLot()
        {
            var card = _deck[0];
            _deck.RemoveAt(0);
            return card;
        }

        public AuctionState Clone() => new AuctionState(this);
    }
}
