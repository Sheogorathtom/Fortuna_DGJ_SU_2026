using Fortuna.Core.Commands;

namespace Fortuna.Core.Auction
{
    /// <summary>Команда аукциона. Состояние аукциона меняется только через них (как ICommand в бою).</summary>
    public interface IAuctionCommand
    {
        PlayerId Issuer { get; }
        ValidationResult Validate(AuctionContext context);
        void Execute(AuctionContext context);
    }

    internal static class AuctionGuards
    {
        public static ValidationResult IsIssuersDecision(AuctionContext context, PlayerId issuer)
        {
            var state = context.State;
            if (!state.IsStarted) return ValidationResult.Fail(RuleViolation.GameNotStarted, "Auction has not started.");
            if (state.IsOver) return ValidationResult.Fail(RuleViolation.AuctionOver);
            if (state.ToAct != issuer) return ValidationResult.Fail(RuleViolation.NotYourTurn, $"Waiting for {state.ToAct}.");
            return ValidationResult.Ok;
        }
    }

    /// <summary>
    /// Ставка: Amount — итоговая сумма (кнопки +1/+2/+5 только набирают её в UI).
    /// Торги: больше текущей ставки, не меньше минимальной и не больше своих монет.
    /// Соперник без монет: ставка 0 — взять карту бесплатно.
    /// </summary>
    public sealed class PlaceBidCommand : IAuctionCommand
    {
        public PlayerId Issuer { get; }
        public int Amount { get; }

        public PlaceBidCommand(PlayerId issuer, int amount)
        {
            Issuer = issuer;
            Amount = amount;
        }

        /// <summary>Взять карту бесплатно, когда у соперника 0 монет.</summary>
        public static PlaceBidCommand TakeFree(PlayerId issuer) => new PlaceBidCommand(issuer, 0);

        public ValidationResult Validate(AuctionContext context)
        {
            var result = AuctionGuards.IsIssuersDecision(context, Issuer);
            if (!result.IsValid) return result;

            var state = context.State;
            if (state.LotMode == LotMode.FreeChoice)
                return Amount == 0
                    ? ValidationResult.Ok
                    : ValidationResult.Fail(RuleViolation.InvalidBid, "Opponent has no coins: take the card for free (bid 0) or pass.");

            if (Amount < context.Rules.MinOpeningBid)
                return ValidationResult.Fail(RuleViolation.InvalidBid, $"Minimum bid is {context.Rules.MinOpeningBid}.");
            if (Amount <= state.CurrentBid)
                return ValidationResult.Fail(RuleViolation.BidTooLow, $"Bid must be higher than {state.CurrentBid}.");
            if (Amount > state.Get(Issuer).Coins)
                return ValidationResult.Fail(RuleViolation.NotEnoughCoins, $"{Issuer} has {state.Get(Issuer).Coins} coins.");
            return ValidationResult.Ok;
        }

        public void Execute(AuctionContext context)
        {
            var state = context.State;
            context.Emit(new BidPlaced(Issuer, Amount));

            if (state.LotMode == LotMode.FreeChoice)
            {
                AuctionFlow.AwardAndContinue(context, Issuer, 0, AwardReason.FreeTake);
                return;
            }

            state.CurrentBid = Amount;
            state.HighBidder = Issuer;
            state.ToAct = Issuer.Opponent();
        }
    }

    /// <summary>
    /// Пас. Торги: завершает лот, автор последней ставки получает карту и платит; открывающий без ставки пасовать не может.
    /// Соперник без монет: карта бесплатно уходит безденежному (пас разрешён первым ходом).
    /// </summary>
    public sealed class PassCommand : IAuctionCommand
    {
        public PlayerId Issuer { get; }

        public PassCommand(PlayerId issuer) => Issuer = issuer;

        public ValidationResult Validate(AuctionContext context)
        {
            var result = AuctionGuards.IsIssuersDecision(context, Issuer);
            if (!result.IsValid) return result;

            var state = context.State;
            if (state.LotMode == LotMode.Bidding && !state.HighBidder.HasValue)
                return ValidationResult.Fail(RuleViolation.OpeningBidRequired, $"The opener must bid at least {context.Rules.MinOpeningBid}.");
            return ValidationResult.Ok;
        }

        public void Execute(AuctionContext context)
        {
            var state = context.State;
            context.Emit(new BidPassed(Issuer));

            if (state.LotMode == LotMode.FreeChoice)
                AuctionFlow.AwardAndContinue(context, Issuer.Opponent(), 0, AwardReason.PassedToMoneyless);
            else
                AuctionFlow.AwardAndContinue(context, state.HighBidder.Value, state.CurrentBid, AwardReason.Bid);
        }
    }
}
