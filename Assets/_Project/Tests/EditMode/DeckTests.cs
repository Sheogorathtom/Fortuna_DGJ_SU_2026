using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Events;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    public class DeckTests
    {
        // ---------- Старт ----------

        [Test]
        public void EachPlayer_Starts_With5InHand_And15InDeck()
        {
            var state = Start().State;
            foreach (var id in new[] { PlayerId.Left, PlayerId.Right })
            {
                Assert.AreEqual(5, state.GetPlayer(id).Hand.Count);
                Assert.AreEqual(15, state.GetPlayer(id).DeckCount);
            }
        }

        [Test]
        public void Deck_Is8Minions_5Healers_4Strikes_3Blasts()
        {
            var player = Start().State.GetPlayer(PlayerId.Left);
            var all = player.Hand.Concat(player.Deck).Select(c => c.Definition.Id).ToList();

            Assert.AreEqual(20, all.Count);
            Assert.AreEqual(8, all.Count(id => id == CardIds.Minion));
            Assert.AreEqual(5, all.Count(id => id == CardIds.Healer));
            Assert.AreEqual(4, all.Count(id => id == CardIds.Strike));
            Assert.AreEqual(3, all.Count(id => id == CardIds.Blast));
        }

        [Test]
        public void SameSeed_GivesSameHands()
        {
            var a = Start(seed: 777).State.GetPlayer(PlayerId.Left).Hand.Select(c => c.Definition.Id);
            var b = Start(seed: 777).State.GetPlayer(PlayerId.Left).Hand.Select(c => c.Definition.Id);
            CollectionAssert.AreEqual(a.ToList(), b.ToList());
        }

        [Test]
        public void CardInstanceIds_AreUnique()
        {
            var state = Start().State;
            var ids = new[] { PlayerId.Left, PlayerId.Right }
                .SelectMany(p => state.GetPlayer(p).Hand.Concat(state.GetPlayer(p).Deck))
                .Select(c => c.Id).ToList();
            Assert.AreEqual(40, ids.Distinct().Count());
        }

        // ---------- Добор ----------

        [Test]
        public void Draw_HappensAtEndOfOwnTurn_NotAtStart()
        {
            var engine = Start(); // ходит Right
            var right = engine.State.GetPlayer(PlayerId.Right);
            var left = engine.State.GetPlayer(PlayerId.Left);
            Assert.AreEqual(5, right.Hand.Count, "Первый игрок в начале первого хода не добирает.");

            var result = engine.EndTurn();

            Assert.AreEqual(6, right.Hand.Count);
            Assert.AreEqual(14, right.DeckCount);
            Assert.AreEqual(5, left.Hand.Count, "Соперник в начале своего хода не добирает.");
            var drawn = result.Events.OfType<CardDrawn>().Single();
            Assert.AreEqual(PlayerId.Right, drawn.Player);

            // Добор идёт до TurnEnded: карта приходит в конце своего хода.
            var types = result.Events.Select(e => e.GetType()).ToList();
            Assert.Less(types.IndexOf(typeof(CardDrawn)), types.IndexOf(typeof(TurnEnded)));
        }

        [Test]
        public void FullHand_DrawnCardBurns()
        {
            var engine = Start();
            var right = engine.State.GetPlayer(PlayerId.Right);
            engine.GiveCard(PlayerId.Right, CardIds.Strike); // 6 карт
            var topCard = right.Deck[right.DeckCount - 1];

            var result = engine.EndTurn();

            Assert.AreEqual(6, right.Hand.Count);
            Assert.AreEqual(14, right.DeckCount);
            var burned = result.Events.OfType<CardBurned>().Single();
            Assert.AreEqual(topCard.Id, burned.CardId);
            Assert.IsEmpty(result.Events.OfType<CardDrawn>());
        }

        [Test]
        public void EmptyDeck_General_Takes2DamagePerMissedCard()
        {
            var engine = Start();
            engine.State.GetPlayer(PlayerId.Right).DeckCards.Clear();
            var general = engine.State.GetGeneral(PlayerId.Right);

            var result = engine.EndTurn();

            Assert.AreEqual(23, general.Hp);
            Assert.AreEqual(PlayerId.Right, result.Events.OfType<CardDrawFailed>().Single().Player);

            engine.EndTurn();
            engine.EndTurn(); // второй пропущенный добор Right
            Assert.AreEqual(21, general.Hp);
        }

        [Test]
        public void EmptyDeck_CanKillGeneral_AndEndTheMatch()
        {
            var engine = Start();
            engine.State.GetPlayer(PlayerId.Right).DeckCards.Clear();
            engine.State.GetGeneral(PlayerId.Right).Hp = 2;

            var result = engine.EndTurn();

            Assert.IsTrue(engine.State.IsOver);
            Assert.AreEqual(PlayerId.Left, engine.State.Winner);
            Assert.IsEmpty(result.Events.OfType<TurnStarted>(), "Следующий ход не начинается после конца матча.");
        }

        // ---------- Replace ----------

        [Test]
        public void Replace_SwapsCardInPlace_WithoutMana()
        {
            var engine = Start();
            var right = engine.State.GetPlayer(PlayerId.Right);
            var old = right.Hand[2];
            int manaBefore = right.Mana;

            var result = engine.Execute(new ReplaceCommand(PlayerId.Right, old.Id));

            result.AssertAccepted();
            Assert.AreEqual(5, right.Hand.Count);
            Assert.AreEqual(15, right.DeckCount);
            Assert.AreEqual(manaBefore, right.Mana);
            var replaced = result.Events.OfType<CardReplaced>().Single();
            Assert.AreEqual(old.Id, replaced.ReturnedCardId);
            Assert.AreEqual(replaced.DrawnCardId, right.Hand[2].Id, "Новая карта встаёт на место старой.");
        }

        [Test]
        public void Replace_OncePerTurn_ResetsNextTurn()
        {
            var engine = Start();
            var right = engine.State.GetPlayer(PlayerId.Right);
            engine.Execute(new ReplaceCommand(PlayerId.Right, right.Hand[0].Id)).AssertAccepted();
            engine.Execute(new ReplaceCommand(PlayerId.Right, right.Hand[1].Id)).AssertRejected(RuleViolation.ReplaceAlreadyUsed);

            engine.EndTurn();
            engine.EndTurn();
            engine.Execute(new ReplaceCommand(PlayerId.Right, right.Hand[0].Id)).AssertAccepted();
        }

        [Test]
        public void Replace_CanReturnTheSameCard()
        {
            var engine = Start();
            var right = engine.State.GetPlayer(PlayerId.Right);
            right.DeckCards.Clear(); // в колоде окажется только возвращённая карта
            var card = right.Hand[0];

            engine.Execute(new ReplaceCommand(PlayerId.Right, card.Id)).AssertAccepted();

            Assert.AreSame(card, right.Hand[0]);
            Assert.AreEqual(0, right.DeckCount);
        }

        [Test]
        public void Replace_Rejected_WhenNotYourTurn_OrCardNotInHand()
        {
            var engine = Start(); // ходит Right
            var left = engine.State.GetPlayer(PlayerId.Left);
            engine.Execute(new ReplaceCommand(PlayerId.Left, left.Hand[0].Id)).AssertRejected(RuleViolation.NotYourTurn);
            engine.Execute(new ReplaceCommand(PlayerId.Right, left.Hand[0].Id)).AssertRejected(RuleViolation.CardNotInHand);
        }

        [Test]
        public void Clone_CopiesHandDeckAndRandom()
        {
            var engine = Start();
            var sim = engine.CloneForSimulation();
            var right = engine.State.GetPlayer(PlayerId.Right);
            var simRight = sim.State.GetPlayer(PlayerId.Right);

            sim.Execute(new ReplaceCommand(PlayerId.Right, simRight.Hand[0].Id)).AssertAccepted();
            sim.EndTurn();

            Assert.AreEqual(5, right.Hand.Count);
            Assert.AreEqual(15, right.DeckCount);
            Assert.AreEqual(0, right.ReplacesUsedThisTurn);

            // Одинаковый генератор: настоящий матч повторит то же самое.
            engine.Execute(new ReplaceCommand(PlayerId.Right, right.Hand[0].Id)).AssertAccepted();
            Assert.AreEqual(simRight.Hand[0].Id, right.Hand[0].Id);
        }
    }
}
