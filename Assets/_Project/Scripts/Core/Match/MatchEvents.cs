using Fortuna.Core.Events;

namespace Fortuna.Core.Match
{
    public sealed class MatchStarted : IGameEvent
    {
        public int WinsNeeded { get; }

        public MatchStarted(int winsNeeded) => WinsNeeded = winsNeeded;

        public override string ToString() => $"MatchStarted to {WinsNeeded}";
    }

    /// <summary>Начался раунд (или его переигровка после ничьей): дальше идёт аукцион.</summary>
    public sealed class RoundStarted : IGameEvent
    {
        public int RoundNumber { get; }
        /// <summary>1 — первая попытка; 2, 3… — переигровки после ничьей.</summary>
        public int Attempt { get; }
        public PlayerId FirstPlayer { get; }

        public RoundStarted(int roundNumber, int attempt, PlayerId firstPlayer)
        {
            RoundNumber = roundNumber;
            Attempt = attempt;
            FirstPlayer = firstPlayer;
        }

        public override string ToString() => $"RoundStarted #{RoundNumber}.{Attempt} first {FirstPlayer}";
    }

    /// <summary>Аукцион раунда окончен, руки готовы. View проигрывает переход и вызывает BeginBattle.</summary>
    public sealed class AuctionPhaseCompleted : IGameEvent
    {
        public int RoundNumber { get; }

        public AuctionPhaseCompleted(int roundNumber) => RoundNumber = roundNumber;

        public override string ToString() => $"AuctionPhaseCompleted #{RoundNumber}";
    }

    /// <summary>Бой раунда окончен. Winner == null — ничья: раунд переигрывается с новым аукционом.</summary>
    public sealed class RoundEnded : IGameEvent
    {
        public int RoundNumber { get; }
        public PlayerId? Winner { get; }
        public int LeftWins { get; }
        public int RightWins { get; }
        public bool IsDraw => Winner == null;
        /// <summary>Почему бой окончен: пал генерал или исчерпан лимит ходов.</summary>
        public BattleEndReason Reason { get; }

        public RoundEnded(int roundNumber, PlayerId? winner, int leftWins, int rightWins, BattleEndReason reason = BattleEndReason.GeneralKilled)
        {
            RoundNumber = roundNumber;
            Winner = winner;
            LeftWins = leftWins;
            RightWins = rightWins;
            Reason = reason;
        }

        public override string ToString() => IsDraw ? $"RoundEnded #{RoundNumber} draw" : $"RoundEnded #{RoundNumber} winner {Winner} ({LeftWins}:{RightWins})";
    }

    public sealed class MatchOver : IGameEvent
    {
        public PlayerId Winner { get; }
        public int LeftWins { get; }
        public int RightWins { get; }

        public MatchOver(PlayerId winner, int leftWins, int rightWins)
        {
            Winner = winner;
            LeftWins = leftWins;
            RightWins = rightWins;
        }

        public override string ToString() => $"MatchOver winner {Winner} ({LeftWins}:{RightWins})";
    }
}
