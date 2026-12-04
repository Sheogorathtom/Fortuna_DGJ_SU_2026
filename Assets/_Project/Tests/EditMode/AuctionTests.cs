using System;
using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Auction;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using NUnit.Framework;

namespace Fortuna.Core.Tests
{
    internal static class AuctionTestHelpers
    {
        public static CommandResult Bid(this AuctionEngine engine, PlayerId player, int amount) =>
            engine.Execute(new PlaceBidCommand(player, amount));

        public static CommandResult Pass(this AuctionEngine engine, PlayerId player) =>
            engine.Execute(new PassCommand(player));

        /// <summary>Колода по порядку: 6 юнитов, затем 8 способностей (удобно для ограниченного режима).</summary>
        public static List<string> UnitsThenAbilities() =>
            new[] { CardIds.Minion, CardIds.Minion, CardIds.Healer, CardIds.Healer, CardIds.Mage, CardIds.Mage }
                .Concat(CardIds.Abilities.Take(8)).ToList();

        public static AuctionEngine Started(AuctionRules rules = null, PlayerId opener = PlayerId.Left, Action<AuctionState> prepare = null)
        {
            var engine = AuctionEngine.CreateWithDeck(rules ?? new AuctionRules(), UnitsThenAbilities());
            prepare?.Invoke(engine.State);
            engine.Start(opener);
            return engine;
        }

        public static int CountUnits(this AuctionEngine engine, PlayerId player) =>
            engine.CardsOf(player).Count(engine.Rules.IsUnit);
    }

    public class AuctionDeckTests
    {
        [Test]
        public void Deck_Has6Units_TwoOfEachType_And8DistinctAbilities()
        {
            var rules = new AuctionRules();
            var deck = AuctionDeckBuilder.Build(rules, new GameRandom(7));

            Assert.AreEqual(14, deck.Cards.Count);
            foreach (var unit in CardIds.Units)
                Assert.AreEqual(2, deck.Cards.Count(c => c == unit), unit);
            var abilities = deck.Cards.Where(c => !rules.IsUnit(c)).ToList();
            Assert.AreEqual(8, abilities.Count);
            Assert.AreEqual(8, abilities.Distinct().Count(), "Способности на аукционе все разные.");
            Assert.AreEqual(3, deck.ExcludedAbilities.Count, "8 из 11 на аукционе, 3 вне его.");
            foreach (var excluded in deck.ExcludedAbilities) CollectionAssert.DoesNotContain(abilities, excluded);
        }

        [Test]
        public void ExcludedAbility_IsGuaranteedInNextAuction()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                var random = new GameRandom(seed);
                var first = AuctionDeckBuilder.Build(new AuctionRules(), random);
                var second = AuctionDeckBuilder.Build(new AuctionRules(), random, first.ExcludedAbilities);
                CollectionAssert.IsSubsetOf(first.ExcludedAbilities, second.Cards, $"seed {seed}");
            }
        }

        [Test]
        public void SameSeed_SameDeck()
        {
            var a = AuctionDeckBuilder.Build(new AuctionRules(), new GameRandom(42));
            var b = AuctionDeckBuilder.Build(new AuctionRules(), new GameRandom(42));
            CollectionAssert.AreEqual(a.Cards, b.Cards);
        }

        [Test]
        public void RestrictedMode_UnitsFirst_ThenAbilities()
        {
            var rules = new AuctionRules { Mode = AuctionMode.Restricted };
            var deck = AuctionDeckBuilder.Build(rules, new GameRandom(3));
            Assert.IsTrue(deck.Cards.Take(6).All(rules.IsUnit));
            Assert.IsTrue(deck.Cards.Skip(6).All(c => !rules.IsUnit(c)));
        }

        [Test]
        public void InconsistentRules_AreRejected()
        {
            Assert.Throws<InvalidOperationException>(() => new AuctionRules { AbilitiesPerAuction = 7 }.Validate());
            Assert.Throws<InvalidOperationException>(() => new AuctionRules { Mode = AuctionMode.Restricted, UnitsPerPlayer = 2, AbilitiesPerPlayer = 5 }.Validate());
            Assert.DoesNotThrow(() => new AuctionRules().ValidateAgainst(DefaultCards.CreateCatalog()));
        }
    }

    public class AuctionBiddingTests
    {
        [Test]
        public void Start_OpensFirstLot_ByFirstOpener()
        {
            var engine = AuctionEngine.CreateWithDeck(new AuctionRules(), AuctionTestHelpers.UnitsThenAbilities());
            var events = engine.Start(PlayerId.Right);

            Assert.IsInstanceOf<AuctionStarted>(events[0]);
            var lot = (LotOpened)events[1];
            Assert.AreEqual(PlayerId.Right, lot.Opener);
            Assert.AreEqual(CardIds.Minion, lot.CardId);
            Assert.AreEqual(13, lot.DeckRemaining);
            Assert.AreEqual(LotMode.Bidding, engine.State.LotMode);
            Assert.IsTrue(engine.State.IsWaitingFor(PlayerId.Right));
            Assert.AreEqual(20, engine.State.Get(PlayerId.Left).Coins);
        }

        [Test]
        public void Opener_MustBidAtLeastOne_CannotPass()
        {
            var engine = AuctionTestHelpers.Started();
            engine.Pass(PlayerId.Left).AssertRejected(RuleViolation.OpeningBidRequired);
            engine.Bid(PlayerId.Left, 0).AssertRejected(RuleViolation.InvalidBid);
            engine.Bid(PlayerId.Left, 1).AssertAccepted();
        }

        [Test]
        public void Bid_MustBeHigher_Affordable_AndInTurn()
        {
            var engine = AuctionTestHelpers.Started();
            engine.Bid(PlayerId.Right, 1).AssertRejected(RuleViolation.NotYourTurn);
            engine.Bid(PlayerId.Left, 21).AssertRejected(RuleViolation.NotEnoughCoins);
            engine.Bid(PlayerId.Left, 3).AssertAccepted();
            engine.Bid(PlayerId.Right, 3).AssertRejected(RuleViolation.BidTooLow);
            engine.Bid(PlayerId.Right, 4).AssertAccepted();
            Assert.AreEqual(4, engine.State.CurrentBid);
            Assert.AreEqual(PlayerId.Right, engine.State.HighBidder);
        }

        [Test]
        public void Pass_LastBidderWinsAndPays_NextLotOpenedByOther()
        {
            var engine = AuctionTestHelpers.Started();
            engine.Bid(PlayerId.Left, 1).AssertAccepted();
            engine.Bid(PlayerId.Right, 3).AssertAccepted();
            engine.Bid(PlayerId.Left, 5).AssertAccepted();
            var result = engine.Pass(PlayerId.Right);

            result.AssertAccepted();
            var award = result.Events.OfType<LotAwarded>().Single();
            Assert.AreEqual(PlayerId.Left, award.Winner);
            Assert.AreEqual(5, award.Price);
            Assert.AreEqual(AwardReason.Bid, award.Reason);
            Assert.AreEqual(15, engine.State.Get(PlayerId.Left).Coins);
            Assert.AreEqual(20, engine.State.Get(PlayerId.Right).Coins, "Проигравший торги не платит.");
            CollectionAssert.AreEqual(new[] { CardIds.Minion }, engine.CardsOf(PlayerId.Left));

            var next = result.Events.OfType<LotOpened>().Single();
            Assert.AreEqual(2, next.LotNumber);
            Assert.AreEqual(PlayerId.Right, next.Opener, "Следующий лот открывает другой участник.");
            Assert.IsTrue(engine.State.IsWaitingFor(PlayerId.Right));
        }

        [Test]
        public void OpenerAlternates_EvenWhenSameWinner()
        {
            var engine = AuctionTestHelpers.Started();
            engine.Bid(PlayerId.Left, 1).AssertAccepted();
            engine.Pass(PlayerId.Right).AssertAccepted();   // лот 1 — Left
            engine.Bid(PlayerId.Right, 1).AssertAccepted(); // лот 2 открывает Right
            engine.Bid(PlayerId.Left, 2).AssertAccepted();
            engine.Pass(PlayerId.Right).AssertAccepted();   // лот 2 — снова Left
            Assert.AreEqual(PlayerId.Left, engine.State.LotOpener, "Лот 3 открывает Left.");
        }

        [Test]
        public void NotEnoughCoinsToRaise_OnlyPass()
        {
            var engine = AuctionTestHelpers.Started(prepare: s => s.Get(PlayerId.Right).Coins = 3);
            engine.Bid(PlayerId.Left, 3).AssertAccepted();

            var actions = AuctionLegalActions.Enumerate(engine);
            Assert.AreEqual(1, actions.Count);
            Assert.IsInstanceOf<PassCommand>(actions[0]);
            engine.Bid(PlayerId.Right, 4).AssertRejected(RuleViolation.NotEnoughCoins);
        }

        [Test]
        public void Clone_IsIndependent()
        {
            var engine = AuctionTestHelpers.Started();
            var sim = engine.CloneForSimulation();
            sim.Bid(PlayerId.Left, 5).AssertAccepted();
            sim.Pass(PlayerId.Right).AssertAccepted();

            Assert.AreEqual(20, engine.State.Get(PlayerId.Left).Coins);
            Assert.AreEqual(0, engine.CardsOf(PlayerId.Left).Count);
            Assert.AreEqual(14 - 1, engine.State.Deck.Count);
        }
    }

    /// <summary>Особые ситуации GDD §2 (свободный режим).</summary>
    public class AuctionSpecialCasesTests
    {
        [Test]
        public void SevenCards_RestGoFreeToOpponent_AndAuctionEnds()
        {
            var engine = AuctionTestHelpers.Started();
            CommandResult last = null;
            for (int i = 0; i < 7; i++)
            {
                var opener = engine.State.LotOpener;
                engine.Bid(opener, opener == PlayerId.Left ? 1 : 1).AssertAccepted();
                if (opener == PlayerId.Right) engine.Bid(PlayerId.Left, 2).AssertAccepted();
                last = engine.Pass(PlayerId.Right);
                last.AssertAccepted();
            }

            Assert.AreEqual(7, engine.CardsOf(PlayerId.Left).Count);
            Assert.AreEqual(7, engine.CardsOf(PlayerId.Right).Count);
            Assert.IsTrue(engine.State.IsOver);
            var free = last.Events.OfType<LotAwarded>().Skip(1).ToList();
            Assert.AreEqual(7, free.Count);
            Assert.IsTrue(free.All(a => a.Winner == PlayerId.Right && a.Price == 0 && a.Reason == AwardReason.OpponentAtLimit));
            var end = last.Events.OfType<AuctionEnded>().Single();
            Assert.AreEqual(20, end.RightCoinsBurned, "Остаток монет сгорает.");
        }

        [Test]
        public void OpponentHasNoCoins_MoneyedTakesFreeOrPasses()
        {
            var engine = AuctionTestHelpers.Started(prepare: s => s.Get(PlayerId.Left).Coins = 0);

            // Лот 1 открывает Left (без монет) — решает Right; пас разрешён первым ходом.
            Assert.AreEqual(LotMode.FreeChoice, engine.State.LotMode);
            Assert.IsTrue(engine.State.IsWaitingFor(PlayerId.Right));
            var pass = engine.Pass(PlayerId.Right);
            pass.AssertAccepted();
            Assert.AreEqual(AwardReason.PassedToMoneyless, pass.Events.OfType<LotAwarded>().Single().Reason);
            Assert.AreEqual(1, engine.CardsOf(PlayerId.Left).Count);

            // Лот 2 — снова решает Right: берёт бесплатно.
            engine.Bid(PlayerId.Right, 3).AssertRejected(RuleViolation.InvalidBid);
            var take = engine.Execute(PlaceBidCommand.TakeFree(PlayerId.Right));
            take.AssertAccepted();
            var award = take.Events.OfType<LotAwarded>().Single();
            Assert.AreEqual(PlayerId.Right, award.Winner);
            Assert.AreEqual(0, award.Price);
            Assert.AreEqual(20, engine.State.Get(PlayerId.Right).Coins);
        }

        [Test]
        public void MoneylessReaches7_RestGoFreeToOpponent()
        {
            var engine = AuctionTestHelpers.Started(prepare: s => s.Get(PlayerId.Left).Coins = 0);
            for (int i = 0; i < 6; i++) engine.Pass(PlayerId.Right).AssertAccepted();
            var last = engine.Pass(PlayerId.Right);

            Assert.AreEqual(7, engine.CardsOf(PlayerId.Left).Count);
            Assert.IsTrue(engine.State.IsOver);
            Assert.AreEqual(7, last.Events.OfType<LotAwarded>().Count(a => a.Winner == PlayerId.Right && a.Reason == AwardReason.OpponentAtLimit));
        }

        [Test]
        public void BothHaveNoCoins_CardsDealtAlternately()
        {
            var engine = AuctionEngine.CreateWithDeck(new AuctionRules(), AuctionTestHelpers.UnitsThenAbilities());
            engine.State.Get(PlayerId.Left).Coins = 0;
            engine.State.Get(PlayerId.Right).Coins = 0;
            var events = engine.Start(PlayerId.Right);

            Assert.IsTrue(engine.State.IsOver);
            var awards = events.OfType<LotAwarded>().ToList();
            Assert.AreEqual(14, awards.Count);
            for (int i = 0; i < awards.Count; i++)
            {
                Assert.AreEqual(i % 2 == 0 ? PlayerId.Right : PlayerId.Left, awards[i].Winner, $"lot {i + 1}");
                // На последнем лоте у одного уже 7 карт — карта уходит по лимиту, к тому же участнику.
                Assert.AreEqual(i < 13 ? AwardReason.NoCoins : AwardReason.OpponentAtLimit, awards[i].Reason, $"lot {i + 1}");
            }
        }

        [Test]
        public void SpendingAllCoins_SwitchesToFreeChoice()
        {
            var engine = AuctionTestHelpers.Started(prepare: s => s.Get(PlayerId.Left).Coins = 4);
            engine.Bid(PlayerId.Left, 4).AssertAccepted();
            engine.Pass(PlayerId.Right).AssertAccepted();

            Assert.AreEqual(0, engine.State.Get(PlayerId.Left).Coins);
            Assert.AreEqual(LotMode.FreeChoice, engine.State.LotMode);
            Assert.IsTrue(engine.State.IsWaitingFor(PlayerId.Right));
        }

        [Test]
        public void AuctionOver_RejectsCommands()
        {
            var engine = AuctionEngine.CreateWithDeck(new AuctionRules(), AuctionTestHelpers.UnitsThenAbilities());
            engine.State.Get(PlayerId.Left).Coins = 0;
            engine.State.Get(PlayerId.Right).Coins = 0;
            engine.Start(PlayerId.Left);
            engine.Pass(PlayerId.Left).AssertRejected(RuleViolation.AuctionOver);
        }
    }

    /// <summary>Ограниченный режим: 3 юнита и 4 способности каждому, монеты общие.</summary>
    public class AuctionRestrictedTests
    {
        private static AuctionRules Restricted() => new AuctionRules { Mode = AuctionMode.Restricted };

        [Test]
        public void UnitLimitReached_RemainingUnitsGoFreeToOpponent()
        {
            var engine = AuctionTestHelpers.Started(Restricted());
            CommandResult last = null;
            for (int i = 0; i < 3; i++)
            {
                if (engine.State.LotOpener == PlayerId.Left) engine.Bid(PlayerId.Left, 1).AssertAccepted();
                else { engine.Bid(PlayerId.Right, 1).AssertAccepted(); engine.Bid(PlayerId.Left, 2).AssertAccepted(); }
                last = engine.Pass(PlayerId.Right);
            }

            Assert.AreEqual(3, engine.CountUnits(PlayerId.Left));
            Assert.AreEqual(3, engine.CountUnits(PlayerId.Right), "Остальные юниты бесплатно ушли сопернику.");
            Assert.IsTrue(last.Events.OfType<LotAwarded>().Skip(1).All(a => a.Winner == PlayerId.Right && a.Reason == AwardReason.OpponentAtLimit));
            Assert.AreEqual(LotMode.Bidding, engine.State.LotMode, "Способности снова разыгрываются на торгах.");
            Assert.IsFalse(engine.Rules.IsUnit(engine.State.CurrentLot));
        }

        [Test]
        public void CoinsAreShared_SpentOnUnits_MeansNoCoinsForAbilities()
        {
            var engine = AuctionTestHelpers.Started(Restricted());
            engine.Bid(PlayerId.Left, 20).AssertAccepted();
            engine.Pass(PlayerId.Right).AssertAccepted();

            Assert.AreEqual(0, engine.State.Get(PlayerId.Left).Coins);
            while (!engine.State.IsOver)
                engine.Pass(engine.State.ToAct).AssertAccepted(); // Right пасует — карты уходят безденежному, пока у него не лимит

            Assert.AreEqual(3, engine.CountUnits(PlayerId.Left));
            Assert.AreEqual(4, engine.CardsOf(PlayerId.Left).Count - engine.CountUnits(PlayerId.Left));
            Assert.AreEqual(3, engine.CountUnits(PlayerId.Right));
        }

        [Test]
        public void BothNoCoins_DealtAlternately_SkippingTypeLimit()
        {
            var engine = AuctionEngine.CreateWithDeck(Restricted(), AuctionTestHelpers.UnitsThenAbilities());
            engine.State.Get(PlayerId.Left).Coins = 0;
            engine.State.Get(PlayerId.Right).Coins = 0;
            engine.Start(PlayerId.Left);

            Assert.IsTrue(engine.State.IsOver);
            foreach (var player in new[] { PlayerId.Left, PlayerId.Right })
            {
                Assert.AreEqual(3, engine.CountUnits(player));
                Assert.AreEqual(7, engine.CardsOf(player).Count);
            }
        }
    }

    /// <summary>Fuzz: случайные разрешённые решения до конца аукциона, в обоих режимах.</summary>
    public class AuctionFuzzTests
    {
        [TestCase(AuctionMode.Free, 1)]
        [TestCase(AuctionMode.Free, 2)]
        [TestCase(AuctionMode.Free, 3)]
        [TestCase(AuctionMode.Restricted, 4)]
        [TestCase(AuctionMode.Restricted, 5)]
        [TestCase(AuctionMode.Restricted, 6)]
        public void RandomAuctions_AlwaysEndWithSevenEach(AuctionMode mode, int seed)
        {
            var rules = new AuctionRules { Mode = mode };
            var engine = AuctionEngine.CreateNew(rules, seed);
            engine.Start(seed % 2 == 0 ? PlayerId.Left : PlayerId.Right);
            var random = new Random(seed);
            int spent = 0;

            for (int step = 0; step < 2000 && !engine.State.IsOver; step++)
            {
                var actions = AuctionLegalActions.Enumerate(engine);
                Assert.IsNotEmpty(actions, "Пока аукцион идёт, решение всегда есть.");
                // Чаще маленькие повышения, иногда пас — торги получаются разными.
                var action = random.NextDouble() < 0.4 ? actions[0] : actions[random.Next(Math.Min(actions.Count, 4))];
                var result = engine.Execute(action);
                result.AssertAccepted();
                spent += result.Events.OfType<LotAwarded>().Sum(a => a.Price);

                foreach (var p in new[] { PlayerId.Left, PlayerId.Right })
                    Assert.GreaterOrEqual(engine.State.Get(p).Coins, 0);
            }

            Assert.IsTrue(engine.State.IsOver);
            int coinsLeft = engine.State.Get(PlayerId.Left).Coins + engine.State.Get(PlayerId.Right).Coins;
            Assert.AreEqual(2 * rules.StartingCoins, coinsLeft + spent, "Монеты тратятся только на выигранные лоты.");
            foreach (var p in new[] { PlayerId.Left, PlayerId.Right })
            {
                Assert.AreEqual(7, engine.CardsOf(p).Count);
                if (mode == AuctionMode.Restricted) Assert.AreEqual(3, engine.CountUnits(p));
            }
        }
    }
}
