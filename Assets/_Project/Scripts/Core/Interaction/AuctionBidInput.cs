using System;
using Fortuna.Core.Auction;

namespace Fortuna.Core.Interaction
{
    /// <summary>
    /// Набор ставки игроком (GDD §2): кнопки +1/+2/+5 копят повышение, «Поставить» отправляет
    /// текущая ставка + повышение, «Пас» — пас. Если соперник без монет, «Поставить» = взять бесплатно.
    /// Чистая логика без Unity: UI только спрашивает, что доступно, и отдаёт команды контроллеру.
    /// </summary>
    public sealed class AuctionBidInput
    {
        public PlayerId Side { get; }

        /// <summary>Накопленное повышение поверх текущей ставки.</summary>
        public int Raise { get; private set; }

        public AuctionBidInput(PlayerId side) => Side = side;

        public bool IsMyDecision(AuctionEngine engine) => engine.State.IsWaitingFor(Side);

        public bool IsFreeChoice(AuctionEngine engine) => IsMyDecision(engine) && engine.State.LotMode == LotMode.FreeChoice;

        /// <summary>Итоговая ставка, которая уйдёт по «Поставить» (0 — взять бесплатно).</summary>
        public int Total(AuctionEngine engine) => IsFreeChoice(engine) ? 0 : engine.State.CurrentBid + Raise;

        public bool CanAdd(AuctionEngine engine, int amount)
        {
            if (amount <= 0 || !IsMyDecision(engine) || engine.State.LotMode != LotMode.Bidding) return false;
            return engine.State.CurrentBid + Raise + amount <= engine.State.Get(Side).Coins;
        }

        public void Add(AuctionEngine engine, int amount)
        {
            if (!CanAdd(engine, amount)) throw new InvalidOperationException($"Cannot raise by {amount}.");
            Raise += amount;
        }

        public void Reset() => Raise = 0;

        public IAuctionCommand PlaceCommand(AuctionEngine engine) =>
            IsFreeChoice(engine) ? PlaceBidCommand.TakeFree(Side) : new PlaceBidCommand(Side, Total(engine));

        public bool CanPlace(AuctionEngine engine) => IsMyDecision(engine) && engine.Validate(PlaceCommand(engine)).IsValid;

        public IAuctionCommand PassCommand() => new PassCommand(Side);

        public bool CanPass(AuctionEngine engine) => IsMyDecision(engine) && engine.Validate(PassCommand()).IsValid;
    }
}
