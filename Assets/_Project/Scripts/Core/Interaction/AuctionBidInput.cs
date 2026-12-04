using System;
using Fortuna.Core.Auction;

namespace Fortuna.Core.Interaction
{
    /// <summary>Почему набранную ставку нельзя отправить (UI показывает окно с объяснением).</summary>
    public enum BidProblem
    {
        None,
        /// <summary>Сейчас не ход игрока или лот не ждёт ставки.</summary>
        NotMyDecision,
        /// <summary>Открывающий лот ставит не меньше AuctionRules.MinOpeningBid.</summary>
        BelowOpeningMinimum,
        /// <summary>Набранная сумма не больше текущей ставки соперника.</summary>
        NotAboveCurrent,
        /// <summary>Набранная сумма больше своих монет.</summary>
        NotEnoughCoins,
        /// <summary>Ядро отклонило команду по другой причине.</summary>
        Rejected,
    }

    /// <summary>
    /// Набор ставки игроком (итерация 2, баг 1.3). В начале каждого своего хода торгов набранная сумма — 0,
    /// сколько бы ни поставил соперник. Кнопки +1/+2/+5 набирают полную ставку (а не прибавку к ставке соперника),
    /// «Сброс» обнуляет только набранное и не отправленное. «Поставить» с суммой не больше текущей или больше
    /// своих монет не отправляется — CheckPlace говорит, почему. Если у соперника нет монет, «Поставить» = взять бесплатно.
    /// Чистая логика без Unity: UI только спрашивает, что доступно, и отдаёт команды контроллеру.
    /// </summary>
    public sealed class AuctionBidInput
    {
        public PlayerId Side { get; }

        /// <summary>Набранная полная ставка (ещё не отправлена).</summary>
        public int Amount { get; private set; }

        public AuctionBidInput(PlayerId side) => Side = side;

        public bool IsMyDecision(AuctionEngine engine) => engine.State.IsWaitingFor(Side);

        public bool IsFreeChoice(AuctionEngine engine) => IsMyDecision(engine) && engine.State.LotMode == LotMode.FreeChoice;

        /// <summary>Ставка, которая уйдёт по «Поставить» (0 — взять бесплатно).</summary>
        public int Total(AuctionEngine engine) => IsFreeChoice(engine) ? 0 : Amount;

        /// <summary>Набирать сумму можно в свой ход торгов; проверка суммы — при отправке (CheckPlace).</summary>
        public bool CanAdd(AuctionEngine engine, int amount) =>
            amount > 0 && IsMyDecision(engine) && engine.State.LotMode == LotMode.Bidding;

        public void Add(AuctionEngine engine, int amount)
        {
            if (!CanAdd(engine, amount)) throw new InvalidOperationException($"Cannot add {amount}.");
            Amount += amount;
        }

        public void Reset() => Amount = 0;

        /// <summary>Хватает ли монет перебить текущую ставку хотя бы на 1 (иначе остаётся только пас).</summary>
        public bool CanOutbid(AuctionEngine engine)
        {
            var state = engine.State;
            int needed = state.HighBidder.HasValue ? state.CurrentBid + 1 : engine.Rules.MinOpeningBid;
            return state.Get(Side).Coins >= needed;
        }

        public BidProblem CheckPlace(AuctionEngine engine)
        {
            if (!IsMyDecision(engine)) return BidProblem.NotMyDecision;
            if (!IsFreeChoice(engine))
            {
                var state = engine.State;
                if (Amount > state.Get(Side).Coins) return BidProblem.NotEnoughCoins;
                if (!state.HighBidder.HasValue && Amount < engine.Rules.MinOpeningBid) return BidProblem.BelowOpeningMinimum;
                if (Amount <= state.CurrentBid) return BidProblem.NotAboveCurrent;
            }
            return engine.Validate(PlaceCommand(engine)).IsValid ? BidProblem.None : BidProblem.Rejected;
        }

        public IAuctionCommand PlaceCommand(AuctionEngine engine) =>
            IsFreeChoice(engine) ? PlaceBidCommand.TakeFree(Side) : new PlaceBidCommand(Side, Amount);

        public bool CanPlace(AuctionEngine engine) => CheckPlace(engine) == BidProblem.None;

        public IAuctionCommand PassCommand() => new PassCommand(Side);

        public bool CanPass(AuctionEngine engine) => IsMyDecision(engine) && engine.Validate(PassCommand()).IsValid;
    }
}
