using System;
using System.Linq;
using Fortuna.AI;
using Fortuna.Core.Auction;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Match;
using NUnit.Framework;

namespace Fortuna.Core.Tests
{
    internal static class MatchTestHelpers
    {
        public static readonly ValueAuctionBidder Bidder = new ValueAuctionBidder(DefaultCards.CreateCatalog());

        /// <summary>Доиграть аукцион ботами за обе стороны и начать бой.</summary>
        public static void FinishAuctionAndBeginBattle(this MatchEngine match)
        {
            for (int i = 0; i < 500 && match.State.Phase == MatchPhase.Auction; i++)
                match.Execute(Bidder.ChooseAction(match.Auction, match.Auction.State.ToAct)).AssertAccepted();
            Assert.AreEqual(MatchPhase.AuctionComplete, match.State.Phase);
            match.BeginBattle();
        }

        /// <summary>Подстроить бой так, чтобы winner выиграл раунд одной атакой.</summary>
        public static void WinBattle(this MatchEngine match, PlayerId winner)
        {
            var state = match.Battle.State;
            if (state.CurrentPlayer != winner) match.Execute(new EndTurnCommand(state.CurrentPlayer)).AssertAccepted();

            var loserGeneral = state.GetGeneral(winner.Opponent());
            loserGeneral.Hp = 1;
            var step = new GridPos(winner == PlayerId.Left ? -1 : 1, 0);
            var attacker = state.SpawnUnit(winner, TestGame.Minion, loserGeneral.Position + step, summoningSick: false);
            match.Execute(new AttackCommand(winner, attacker.Id, loserGeneral.Id)).AssertAccepted();
        }

        /// <summary>Подстроить ничью: генералы рядом по 2 HP, текущий бьёт — оба погибают одновременно.</summary>
        public static void DrawBattle(this MatchEngine match)
        {
            var state = match.Battle.State;
            var me = state.GetGeneral(state.CurrentPlayer);
            var other = state.GetGeneral(state.CurrentPlayer.Opponent());
            var next = me.Position + new GridPos(me.Position.Col == 0 ? 1 : -1, 0);
            state.MoveUnit(other, next);
            me.Hp = 2;
            other.Hp = 2;
            match.Execute(new AttackCommand(me.Owner, me.Id, other.Id)).AssertAccepted();
        }

        public static MatchEngine Started(int seed = 11, MatchRules rules = null)
        {
            var match = new MatchEngine(rules ?? new MatchRules(), seed);
            match.Start();
            return match;
        }
    }

    public class MatchTests
    {
        [Test]
        public void Round1_PlayerOpensAuction_BattleCommandsRejected()
        {
            var match = MatchTestHelpers.Started();

            Assert.AreEqual(MatchPhase.Auction, match.State.Phase);
            Assert.AreEqual(1, match.State.RoundNumber);
            Assert.AreEqual(PlayerId.Left, match.State.FirstPlayer);
            Assert.AreEqual(PlayerId.Left, match.Auction.State.LotOpener);
            match.Execute(new EndTurnCommand(PlayerId.Left)).AssertRejected(RuleViolation.WrongPhase);
            Assert.Throws<InvalidOperationException>(() => match.BeginBattle());
        }

        [Test]
        public void AfterAuction_BattleGetsAuctionHands_FirstPlayerMovesFirst()
        {
            var match = MatchTestHelpers.Started();
            match.FinishAuctionAndBeginBattle();

            Assert.AreEqual(MatchPhase.Battle, match.State.Phase);
            foreach (var p in new[] { PlayerId.Left, PlayerId.Right })
                CollectionAssert.AreEquivalent(match.Auction.CardsOf(p),
                    match.Battle.State.GetPlayer(p).Hand.Concat(match.Battle.State.GetPlayer(p).Deck).Select(c => c.Definition.Id));
            Assert.AreEqual(PlayerId.Left, match.Battle.State.CurrentPlayer);
            Assert.AreEqual(2, match.Battle.State.GetPlayer(PlayerId.Left).Mana);
            match.Execute(new PassCommand(PlayerId.Left)).AssertRejected(RuleViolation.WrongPhase);
        }

        [Test]
        public void FirstPlayer_Alternates_Player_Bot_Player()
        {
            var match = MatchTestHelpers.Started();
            match.FinishAuctionAndBeginBattle();
            match.WinBattle(PlayerId.Left);
            Assert.AreEqual(MatchPhase.RoundComplete, match.State.Phase);
            match.NextRound();

            Assert.AreEqual(2, match.State.RoundNumber);
            Assert.AreEqual(PlayerId.Right, match.State.FirstPlayer);
            Assert.AreEqual(PlayerId.Right, match.Auction.State.LotOpener, "Первый лот раунда 2 открывает бот.");
            match.FinishAuctionAndBeginBattle();
            Assert.AreEqual(PlayerId.Right, match.Battle.State.CurrentPlayer);
            match.WinBattle(PlayerId.Right);
            match.NextRound();

            Assert.AreEqual(3, match.State.RoundNumber);
            Assert.AreEqual(PlayerId.Left, match.State.FirstPlayer);
        }

        [Test]
        public void TwoWins_EndMatch()
        {
            var match = MatchTestHelpers.Started();
            match.FinishAuctionAndBeginBattle();
            match.WinBattle(PlayerId.Right);
            match.NextRound();
            match.FinishAuctionAndBeginBattle();

            var last = match.Battle.State;
            if (last.CurrentPlayer != PlayerId.Right) match.Execute(new EndTurnCommand(last.CurrentPlayer)).AssertAccepted();
            var loser = last.GetGeneral(PlayerId.Left);
            loser.Hp = 1;
            var attacker = last.SpawnUnit(PlayerId.Right, TestGame.Minion, loser.Position + new GridPos(1, 0), summoningSick: false);
            var result = match.Execute(new AttackCommand(PlayerId.Right, attacker.Id, loser.Id));

            result.AssertAccepted();
            Assert.AreEqual(MatchPhase.Over, match.State.Phase);
            Assert.AreEqual(PlayerId.Right, match.State.Winner);
            var over = result.Events.OfType<MatchOver>().Single();
            Assert.AreEqual(0, over.LeftWins);
            Assert.AreEqual(2, over.RightWins);
            Assert.Throws<InvalidOperationException>(() => match.NextRound());
        }

        [Test]
        public void Draw_ReplaysRound_SameFirst_NewAuction_WithGuaranteedAbilities()
        {
            var match = MatchTestHelpers.Started();
            var excluded = match.Auction.State.ExcludedAbilities.ToList();
            match.FinishAuctionAndBeginBattle();
            match.DrawBattle();

            Assert.AreEqual(MatchPhase.RoundComplete, match.State.Phase);
            Assert.AreEqual(0, match.State.WinsOf(PlayerId.Left) + match.State.WinsOf(PlayerId.Right), "Ничья очков не даёт.");

            var events = match.NextRound();
            var round = events.OfType<RoundStarted>().Single();
            Assert.AreEqual(1, round.RoundNumber);
            Assert.AreEqual(2, round.Attempt);
            Assert.AreEqual(PlayerId.Left, round.FirstPlayer, "Кто первый — не меняется.");
            CollectionAssert.IsSubsetOf(excluded, match.Auction.State.Deck.Concat(new[] { match.Auction.State.CurrentLot }).ToList(),
                "Невыпавшие способности гарантированно в новом аукционе.");
        }

        [Test]
        public void NewRound_ResetsCoinsHandsAndBoard()
        {
            var match = MatchTestHelpers.Started();
            match.FinishAuctionAndBeginBattle();
            match.WinBattle(PlayerId.Left);
            match.NextRound();

            Assert.IsNull(match.Battle);
            Assert.AreEqual(match.Rules.Auction.StartingCoins, match.Auction.State.Get(PlayerId.Left).Coins);
            Assert.AreEqual(0, match.Auction.CardsOf(PlayerId.Left).Count);
            match.FinishAuctionAndBeginBattle();
            Assert.AreEqual(25, match.Battle.State.GetGeneral(PlayerId.Left).Hp);
            Assert.AreEqual(2, match.Battle.State.Units.Count(), "Новая доска — только генералы.");
        }

        [Test]
        public void SameSeed_SameMatchStart()
        {
            var a = MatchTestHelpers.Started(seed: 5);
            var b = MatchTestHelpers.Started(seed: 5);
            CollectionAssert.AreEqual(a.Auction.State.Deck, b.Auction.State.Deck);
        }

        [Test]
        public void RestrictedModeFromRules_IsUsedByAuction()
        {
            var rules = new MatchRules { Auction = new AuctionRules { Mode = AuctionMode.Restricted } };
            var match = MatchTestHelpers.Started(rules: rules);
            Assert.AreEqual(AuctionMode.Restricted, match.Auction.State.Mode);
        }

        /// <summary>Полный матч ботами: аукцион (оценка ставок) + бой (GreedyBot), до двух побед.</summary>
        [TestCase(21)]
        [TestCase(22)]
        public void FullMatch_ByBots_Finishes(int seed)
        {
            var match = MatchTestHelpers.Started(seed);
            var battleBot = new GreedyBot();

            for (int step = 0; step < 20000 && match.State.Phase != MatchPhase.Over; step++)
            {
                switch (match.State.Phase)
                {
                    case MatchPhase.Auction:
                        match.Execute(MatchTestHelpers.Bidder.ChooseAction(match.Auction, match.Auction.State.ToAct)).AssertAccepted();
                        break;
                    case MatchPhase.AuctionComplete:
                        match.BeginBattle();
                        break;
                    case MatchPhase.Battle:
                        var side = match.Battle.State.CurrentPlayer;
                        match.Execute(battleBot.ChooseAction(match.Battle, side)).AssertAccepted();
                        break;
                    case MatchPhase.RoundComplete:
                        match.NextRound();
                        break;
                }
            }

            Assert.AreEqual(MatchPhase.Over, match.State.Phase);
            Assert.AreEqual(2, match.State.WinsOf(match.State.Winner.Value));
        }
    }

    public class AuctionBidderTests
    {
        private static readonly ValueAuctionBidder Bidder = MatchTestHelpers.Bidder;

        [TestCase(AuctionMode.Free, 1)]
        [TestCase(AuctionMode.Free, 2)]
        [TestCase(AuctionMode.Restricted, 3)]
        public void BotVsBot_Auction_AlwaysLegal_AndFinishes(AuctionMode mode, int seed)
        {
            var engine = AuctionEngine.CreateNew(new AuctionRules { Mode = mode }, seed);
            engine.Start(PlayerId.Left);
            for (int i = 0; i < 500 && !engine.State.IsOver; i++)
                engine.Execute(Bidder.ChooseAction(engine, engine.State.ToAct)).AssertAccepted();
            Assert.IsTrue(engine.State.IsOver);
        }

        [Test]
        public void ValuableCard_HasHigherLimit_ThanCheapOne()
        {
            var engine = AuctionEngine.CreateNew(new AuctionRules(), 1);
            Assert.Greater(Bidder.Value(CardIds.Mage), Bidder.Value(CardIds.FireballPoint));
            Assert.Greater(Bidder.MaxBid(engine, PlayerId.Left, 1.5), Bidder.MaxBid(engine, PlayerId.Left, 0.5));
            Assert.LessOrEqual(Bidder.MaxBid(engine, PlayerId.Left, 100), 20, "Никогда не больше своих монет.");
        }

        [Test]
        public void Opener_AlwaysBidsMinimum_EvenForCheapCard()
        {
            var deck = new[] { CardIds.FireballPoint }.Concat(AuctionTestHelpers.UnitsThenAbilities().Where(c => c != CardIds.FireballPoint)).ToList();
            var engine = AuctionEngine.CreateWithDeck(new AuctionRules(), deck);
            engine.Start(PlayerId.Left);

            var command = Bidder.ChooseAction(engine, PlayerId.Left);
            Assert.IsInstanceOf<PlaceBidCommand>(command);
            Assert.AreEqual(1, ((PlaceBidCommand)command).Amount);
        }

        [Test]
        public void PassesWhenBidExceedsLimit()
        {
            var deck = new[] { CardIds.FireballPoint }.Concat(AuctionTestHelpers.UnitsThenAbilities().Where(c => c != CardIds.FireballPoint)).ToList();
            var engine = AuctionEngine.CreateWithDeck(new AuctionRules(), deck);
            engine.Start(PlayerId.Left);
            engine.Bid(PlayerId.Left, 10).AssertAccepted();

            Assert.IsInstanceOf<PassCommand>(Bidder.ChooseAction(engine, PlayerId.Right));
        }

        [Test]
        public void FreeChoice_TakesStrongCard_PassesWeakOne()
        {
            var deck = new[] { CardIds.Mage, CardIds.FireballPoint }
                .Concat(AuctionTestHelpers.UnitsThenAbilities().Where(c => c != CardIds.FireballPoint)).Take(14).ToList();
            deck.Remove(CardIds.Mage); // убрать одну копию мага из хвоста, чтобы осталось 14 карт
            deck.Insert(0, CardIds.Mage);
            var engine = AuctionEngine.CreateWithDeck(new AuctionRules(), deck.Take(14));
            engine.State.Get(PlayerId.Left).Coins = 0;
            engine.Start(PlayerId.Left);

            Assert.AreEqual(CardIds.Mage, engine.State.CurrentLot);
            var take = Bidder.ChooseAction(engine, PlayerId.Right);
            Assert.IsInstanceOf<PlaceBidCommand>(take);
            engine.Execute(take).AssertAccepted();

            Assert.AreEqual(CardIds.FireballPoint, engine.State.CurrentLot);
            Assert.IsInstanceOf<PassCommand>(Bidder.ChooseAction(engine, PlayerId.Right));
        }
    }
}
