namespace Fortuna.Core.Commands
{
    /// <summary>Почему команда запрещена. Enum, а не строка: тесты, UI-подсказки и бот сравнивают по значению.</summary>
    public enum RuleViolation
    {
        None = 0,
        GameOver,
        GameNotStarted,
        NotYourTurn,
        UnitNotFound,
        NotYourUnit,
        UnitIsSummoningSick,
        UnitIsStunned,
        UnitAlreadyMoved,
        UnitAlreadyAttacked,
        OutOfBoard,
        CellOccupied,
        Unreachable,
        TargetNotFound,
        CannotAttackAlly,
        TargetNotInRange,
        CardNotInHand,
        NotEnoughMana,
        PlacementRequired,
        InvalidSummonCell,
        TargetRequired,
        InvalidTarget,
        InvalidVariant,

        // Аукцион
        AuctionOver,
        InvalidBid,
        BidTooLow,
        NotEnoughCoins,
        OpeningBidRequired,

        // Матч
        WrongPhase,
    }

    public readonly struct ValidationResult
    {
        public static readonly ValidationResult Ok = new ValidationResult(RuleViolation.None, null);

        public RuleViolation Violation { get; }
        public string Message { get; }
        public bool IsValid => Violation == RuleViolation.None;

        private ValidationResult(RuleViolation violation, string message)
        {
            Violation = violation;
            Message = message;
        }

        public static ValidationResult Fail(RuleViolation violation, string message = null) =>
            new ValidationResult(violation, message ?? violation.ToString());

        public override string ToString() => IsValid ? "Ok" : $"{Violation}: {Message}";
    }
}
