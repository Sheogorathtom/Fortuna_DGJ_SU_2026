using System;
using Fortuna.Core.Auction;

namespace Fortuna.Core.Match
{
    /// <summary>
    /// Настройки матча (GDD §1): до скольких побед, кто первый в раунде 1, правила аукциона и боя.
    /// Слой Game заполнит из MatchConfig.
    /// </summary>
    public sealed class MatchRules
    {
        public int WinsNeeded { get; set; } = 2;

        /// <summary>
        /// Кто открывает первый лот и первым ходит в бою в раунде 1 (по GDD — игрок).
        /// Дальше чередуется по раундам: 2 — соперник, 3 — снова он. Переигровка после ничьей очередь не меняет.
        /// </summary>
        public PlayerId Round1First { get; set; } = PlayerId.Left;

        public AuctionRules Auction { get; set; } = new AuctionRules();
        public GameRules Battle { get; set; } = new GameRules();

        /// <summary>Экспериментальные механики FIXES_v2 (всё выключено — как раньше).</summary>
        public ExperimentalRules Experimental { get; set; } = ExperimentalRules.Classic();

        /// <summary>Кто первый в раунде roundNumber (1, 2, 3…).</summary>
        public PlayerId FirstInRound(int roundNumber) =>
            roundNumber % 2 == 1 ? Round1First : Round1First.Opponent();

        public void Validate()
        {
            if (WinsNeeded <= 0) throw new InvalidOperationException("WinsNeeded must be positive.");
            if (Auction == null || Battle == null) throw new InvalidOperationException("Auction and battle rules are required.");
            if (Experimental == null) throw new InvalidOperationException("Experimental rules are required.");
            Experimental.Validate();
            Auction.Validate();
            Battle.Validate();
            Auction.ValidateAgainst(Battle.Cards);
        }
    }
}
