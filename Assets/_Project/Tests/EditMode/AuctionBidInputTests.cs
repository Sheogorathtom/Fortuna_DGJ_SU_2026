using System.Linq;
using Fortuna.Core.Auction;
using Fortuna.Core.Cards;
using Fortuna.Core.Interaction;
using NUnit.Framework;

namespace Fortuna.Core.Tests
{
    /// <summary>Набор ставки игроком: +1/+2/+5 копят повышение, «Поставить» = текущая + повышение (GDD §2).</summary>
    public class AuctionBidInputTests
    {
        private static AuctionEngine Started(PlayerId opener = PlayerId.Left)
        {
            var engine = AuctionEngine.CreateWithDeck(new AuctionRules(), AuctionTestHelpers.UnitsThenAbilities());
            engine.Start(opener);
            return engine;
        }

        [Test]
        public void Opener_MustPutAtLeastMinimum_PassNotAllowed()
        {
            var engine = Started();
            var input = new AuctionBidInput(PlayerId.Left);

            Assert.IsFalse(input.CanPass(engine), "Открывающий обязан поставить.");
            Assert.IsFalse(input.CanPlace(engine), "Ставка 0 — нельзя.");
            input.Add(engine, 1);
            Assert.AreEqual(1, input.Total(engine));
            Assert.IsTrue(input.CanPlace(engine));
        }

        [Test]
        public void Raises_Accumulate_OnTopOfCurrentBid()
        {
            var engine = Started();
            engine.Bid(PlayerId.Left, 3).AssertAccepted();
            var input = new AuctionBidInput(PlayerId.Right);

            input.Add(engine, 2);
            input.Add(engine, 5);
            Assert.AreEqual(10, input.Total(engine));

            engine.Execute(input.PlaceCommand(engine)).AssertAccepted();
            Assert.AreEqual(10, engine.State.CurrentBid);
            Assert.AreEqual(PlayerId.Right, engine.State.HighBidder);
        }

        [Test]
        public void ZeroRaise_CannotPlace_ButCanPass()
        {
            var engine = Started();
            engine.Bid(PlayerId.Left, 3).AssertAccepted();
            var input = new AuctionBidInput(PlayerId.Right);

            Assert.AreEqual(3, input.Total(engine));
            Assert.IsFalse(input.CanPlace(engine), "Новая ставка должна быть выше текущей.");
            Assert.IsTrue(input.CanPass(engine));
        }

        [Test]
        public void CannotRaise_BeyondOwnCoins()
        {
            var engine = Started();
            engine.Bid(PlayerId.Left, 17).AssertAccepted();
            var input = new AuctionBidInput(PlayerId.Right);

            Assert.IsTrue(input.CanAdd(engine, 2));
            Assert.IsTrue(input.CanAdd(engine, 3 - 0));
            Assert.IsFalse(input.CanAdd(engine, 5), "17 + 5 > 20 монет.");
            input.Add(engine, 2);
            Assert.IsFalse(input.CanAdd(engine, 2), "17 + 2 + 2 > 20.");
            Assert.IsTrue(input.CanAdd(engine, 1));
        }

        [Test]
        public void NotMyTurn_NothingAvailable()
        {
            var engine = Started();
            var input = new AuctionBidInput(PlayerId.Right);

            Assert.IsFalse(input.IsMyDecision(engine));
            Assert.IsFalse(input.CanAdd(engine, 1));
            Assert.IsFalse(input.CanPlace(engine));
            Assert.IsFalse(input.CanPass(engine));
        }

        [Test]
        public void FreeChoice_PlaceTakesFree_PassGivesAway()
        {
            var engine = AuctionEngine.CreateWithDeck(new AuctionRules(), AuctionTestHelpers.UnitsThenAbilities());
            engine.State.Get(PlayerId.Right).Coins = 0;
            engine.Start(PlayerId.Left);
            var input = new AuctionBidInput(PlayerId.Left);

            Assert.IsTrue(input.IsFreeChoice(engine));
            Assert.AreEqual(0, input.Total(engine));
            Assert.IsFalse(input.CanAdd(engine, 1), "В свободном выборе ставок нет.");
            Assert.IsTrue(input.CanPlace(engine));
            Assert.IsTrue(input.CanPass(engine));

            string lot = engine.State.CurrentLot;
            engine.Execute(input.PlaceCommand(engine)).AssertAccepted();
            Assert.AreEqual(lot, engine.CardsOf(PlayerId.Left).Last());
            Assert.AreEqual(20, engine.State.Get(PlayerId.Left).Coins, "Бесплатно.");
        }

        [Test]
        public void Reset_ClearsRaise()
        {
            var engine = Started();
            var input = new AuctionBidInput(PlayerId.Left);
            input.Add(engine, 5);
            input.Reset();
            Assert.AreEqual(0, input.Raise);
        }
    }
}
