using System.Collections.Generic;
using Fortuna.Core.Events;

namespace Fortuna.Core.Auction
{
    /// <summary>Почему карта ушла участнику.</summary>
    public enum AwardReason
    {
        /// <summary>Выиграл торги и заплатил ставку.</summary>
        Bid,
        /// <summary>Соперник без монет — взял бесплатно.</summary>
        FreeTake,
        /// <summary>Участник с монетами спасовал — карта бесплатно ушла безденежному.</summary>
        PassedToMoneyless,
        /// <summary>Соперник набрал лимит (7 карт или лимит типа) — карта бесплатно.</summary>
        OpponentAtLimit,
        /// <summary>У обоих 0 монет — раздача по очереди.</summary>
        NoCoins,
    }

    public sealed class AuctionStarted : IGameEvent
    {
        public AuctionMode Mode { get; }
        public int DeckSize { get; }
        public int StartingCoins { get; }
        public PlayerId FirstOpener { get; }
        /// <summary>Монеты каждой стороны на старте (с бонусами раунда и перками).</summary>
        public int LeftCoins { get; }
        public int RightCoins { get; }

        public AuctionStarted(AuctionMode mode, int deckSize, int startingCoins, PlayerId firstOpener, int? leftCoins = null, int? rightCoins = null)
        {
            Mode = mode;
            DeckSize = deckSize;
            StartingCoins = startingCoins;
            FirstOpener = firstOpener;
            LeftCoins = leftCoins ?? startingCoins;
            RightCoins = rightCoins ?? startingCoins;
        }

        public override string ToString() => $"AuctionStarted {Mode} deck {DeckSize} coins {StartingCoins} opener {FirstOpener}";
    }

    public sealed class LotOpened : IGameEvent
    {
        public int LotNumber { get; }
        public string CardId { get; }
        public PlayerId Opener { get; }
        public int DeckRemaining { get; }
        /// <summary>Лот лежит рубашкой вверх: игрок видит только тип (CardId для View — чтобы открыть после продажи).</summary>
        public bool IsSecret { get; }

        public LotOpened(int lotNumber, string cardId, PlayerId opener, int deckRemaining, bool isSecret = false)
        {
            IsSecret = isSecret;
            LotNumber = lotNumber;
            CardId = cardId;
            Opener = opener;
            DeckRemaining = deckRemaining;
        }

        public override string ToString() => $"LotOpened #{LotNumber} {CardId} by {Opener} ({DeckRemaining} left)";
    }

    public sealed class BidPlaced : IGameEvent
    {
        public PlayerId Player { get; }
        public int Amount { get; }

        public BidPlaced(PlayerId player, int amount)
        {
            Player = player;
            Amount = amount;
        }

        public override string ToString() => $"BidPlaced {Player} {Amount}";
    }

    public sealed class BidPassed : IGameEvent
    {
        public PlayerId Player { get; }

        public BidPassed(PlayerId player) => Player = player;

        public override string ToString() => $"BidPassed {Player}";
    }

    public sealed class LotAwarded : IGameEvent
    {
        public int LotNumber { get; }
        public string CardId { get; }
        public PlayerId Winner { get; }
        public int Price { get; }
        public AwardReason Reason { get; }
        public int CoinsAfter { get; }
        public int CardsAfter { get; }

        public LotAwarded(int lotNumber, string cardId, PlayerId winner, int price, AwardReason reason, int coinsAfter, int cardsAfter)
        {
            LotNumber = lotNumber;
            CardId = cardId;
            Winner = winner;
            Price = price;
            Reason = reason;
            CoinsAfter = coinsAfter;
            CardsAfter = cardsAfter;
        }

        public override string ToString() => $"LotAwarded #{LotNumber} {CardId} -> {Winner} for {Price} ({Reason})";
    }

    /// <summary>Аукцион окончен: у обоих по 7 карт. Остаток монет сгорает.</summary>
    public sealed class AuctionEnded : IGameEvent
    {
        public IReadOnlyList<string> LeftCards { get; }
        public IReadOnlyList<string> RightCards { get; }
        public int LeftCoinsBurned { get; }
        public int RightCoinsBurned { get; }

        public AuctionEnded(IReadOnlyList<string> leftCards, IReadOnlyList<string> rightCards, int leftCoinsBurned, int rightCoinsBurned)
        {
            LeftCards = leftCards;
            RightCards = rightCards;
            LeftCoinsBurned = leftCoinsBurned;
            RightCoinsBurned = rightCoinsBurned;
        }

        public override string ToString() => $"AuctionEnded L{LeftCards.Count} R{RightCards.Count}";
    }
}
