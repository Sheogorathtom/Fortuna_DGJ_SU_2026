using System.Linq;
using Fortuna.Core.Auction;
using Fortuna.Core.Interaction;
using NUnit.Framework;

namespace Fortuna.Core.Tests
{
    /// <summary>
    /// Набор ставки игроком (итерация 2, баг 1.3): своя ставка в начале хода торгов 0, +1/+2/+5 набирают полную сумму,
    /// «Поставить» с суммой не больше текущей или больше своих монет не отправляется (CheckPlace объясняет почему).
    /// </summary>
    public class AuctionBidInputTests
    {
        private static AuctionEngine Started(PlayerId opener = PlayerId.Left)
        {
            var engine = AuctionEngine.CreateWithDeck(new AuctionRules(), AuctionTestHelpers.UnitsThenAbilities());
            engine.Start(opener);
            return engine;
        }

        [Test]
        public void OwnBid_StartsAtZero_EvenAfterOpponentBid()
        {
            var engine = Started();
            engine.Bid(PlayerId.Left, 1).AssertAccepted();
            var input = new AuctionBidInput(PlayerId.Right);

            Assert.AreEqual(0, input.Amount, "Ставка соперника не подставляется в свою.");
            Assert.AreEqual(0, input.Total(engine));
        }

        [Test]
        public void Buttons_TypeFullBid_NotRaiseOverCurrent()
        {
            var engine = Started();
            engine.Bid(PlayerId.Left, 3).AssertAccepted();
            var input = new AuctionBidInput(PlayerId.Right);

            input.Add(engine, 2);
            input.Add(engine, 2);
            Assert.AreEqual(4, input.Total(engine), "2 + 2 = 4, без прибавки к ставке соперника (3).");

            Assert.AreEqual(BidProblem.None, input.CheckPlace(engine));
            engine.Execute(input.PlaceCommand(engine)).AssertAccepted();
            Assert.AreEqual(4, engine.State.CurrentBid);
            Assert.AreEqual(PlayerId.Right, engine.State.HighBidder);
        }

        [Test]
        public void AmountNotAboveCurrent_IsNotPlaced()
        {
            var engine = Started();
            engine.Bid(PlayerId.Left, 3).AssertAccepted();
            var input = new AuctionBidInput(PlayerId.Right);

            Assert.AreEqual(BidProblem.NotAboveCurrent, input.CheckPlace(engine), "Ничего не набрано.");
            input.Add(engine, 2);
            Assert.AreEqual(BidProblem.NotAboveCurrent, input.CheckPlace(engine), "2 < 3.");
            input.Add(engine, 1);
            Assert.AreEqual(BidProblem.NotAboveCurrent, input.CheckPlace(engine), "3 = 3 — тоже нельзя.");
            Assert.IsFalse(input.CanPlace(engine));
            Assert.IsTrue(input.CanPass(engine));

            input.Add(engine, 1);
            Assert.IsTrue(input.CanPlace(engine), "4 > 3.");
        }

        [Test]
        public void AmountAboveOwnCoins_IsNotPlaced()
        {
            var engine = Started();
            engine.Bid(PlayerId.Left, 17).AssertAccepted();
            var input = new AuctionBidInput(PlayerId.Right);

            for (int i = 0; i < 5; i++) input.Add(engine, 5);
            Assert.AreEqual(25, input.Amount, "Набрать можно, проверка — при отправке.");
            Assert.AreEqual(BidProblem.NotEnoughCoins, input.CheckPlace(engine));
            Assert.IsFalse(input.CanPlace(engine));
        }

        [Test]
        public void Opener_MustPutAtLeastMinimum_PassNotAllowed()
        {
            var engine = Started();
            var input = new AuctionBidInput(PlayerId.Left);

            Assert.IsFalse(input.CanPass(engine), "Открывающий обязан поставить.");
            Assert.AreEqual(BidProblem.BelowOpeningMinimum, input.CheckPlace(engine), "Ставка 0 — нельзя.");
            input.Add(engine, 1);
            Assert.AreEqual(1, input.Total(engine));
            Assert.IsTrue(input.CanPlace(engine));
        }

        [Test]
        public void Reset_ClearsOnlyTypedAmount()
        {
            var engine = Started();
            engine.Bid(PlayerId.Left, 3).AssertAccepted();
            var input = new AuctionBidInput(PlayerId.Right);
            input.Add(engine, 5);

            input.Reset();

            Assert.AreEqual(0, input.Amount);
            Assert.AreEqual(3, engine.State.CurrentBid, "Сделанная ставка соперника не меняется.");
            Assert.AreEqual(PlayerId.Left, engine.State.HighBidder);
            Assert.AreEqual(PlayerId.Right, engine.State.ToAct, "Ход торгов не меняется.");
        }

        [Test]
        public void CanOutbid_FalseWhenCoinsDoNotBeatCurrent()
        {
            var engine = Started();
            engine.State.Get(PlayerId.Right).Coins = 5;
            engine.Bid(PlayerId.Left, 5).AssertAccepted();
            Assert.IsFalse(new AuctionBidInput(PlayerId.Right).CanOutbid(engine));
        }

        [Test]
        public void NotMyTurn_NothingAvailable()
        {
            var engine = Started();
            var input = new AuctionBidInput(PlayerId.Right);

            Assert.IsFalse(input.IsMyDecision(engine));
            Assert.IsFalse(input.CanAdd(engine, 1));
            Assert.AreEqual(BidProblem.NotMyDecision, input.CheckPlace(engine));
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
    }
}
