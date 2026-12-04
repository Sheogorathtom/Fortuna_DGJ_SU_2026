using System.Linq;
using Fortuna.Core.Auction;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Core.Interaction;
using Fortuna.Core.Match;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>FIXES_v2 этап 3: режим ставки KeepMyLast, предпросмотр урона, атака в один клик.</summary>
    public class InterfaceStageTests
    {
        // ---------- Режим ставки ----------

        private static AuctionEngine Started()
        {
            var engine = AuctionEngine.CreateWithDeck(new AuctionRules(), AuctionTestHelpers.UnitsThenAbilities());
            engine.Start(PlayerId.Left);
            return engine;
        }

        private static void PlaceAs(AuctionEngine engine, AuctionBidInput input, int amount)
        {
            input.BeginTurn(engine);
            input.Add(engine, amount);
            Assert.AreEqual(BidProblem.None, input.CheckPlace(engine));
            input.NotePlaced(engine);
            engine.Execute(input.PlaceCommand(engine)).AssertAccepted();
            input.Reset();
        }

        [Test]
        public void KeepMyLast_NextTurnStartsAtMyPreviousBid_SameLot()
        {
            var engine = Started();
            var left = new AuctionBidInput(PlayerId.Left, BidMode.KeepMyLast);
            PlaceAs(engine, left, 3);
            engine.Bid(PlayerId.Right, 5).AssertAccepted();

            left.BeginTurn(engine);
            Assert.AreEqual(3, left.Amount, "Начинаю со своей прошлой ставки.");
            left.Add(engine, 2);
            Assert.AreEqual(BidProblem.NotAboveCurrent, left.CheckPlace(engine), "5 не больше 5.");
            left.Add(engine, 1);
            Assert.AreEqual(BidProblem.None, left.CheckPlace(engine));
        }

        [Test]
        public void FromZero_NextTurnStartsAtZero()
        {
            var engine = Started();
            var left = new AuctionBidInput(PlayerId.Left, BidMode.FromZero);
            PlaceAs(engine, left, 3);
            engine.Bid(PlayerId.Right, 5).AssertAccepted();

            left.BeginTurn(engine);
            Assert.AreEqual(0, left.Amount);
        }

        [Test]
        public void KeepMyLast_Reset_ReturnsToMyLastBid_NotZero()
        {
            var engine = Started();
            var left = new AuctionBidInput(PlayerId.Left, BidMode.KeepMyLast);
            PlaceAs(engine, left, 3);
            engine.Bid(PlayerId.Right, 5).AssertAccepted();

            left.BeginTurn(engine);
            left.Add(engine, 5);
            left.Reset();
            Assert.AreEqual(3, left.Amount);
        }

        [Test]
        public void KeepMyLast_NewLot_StartsAtZero()
        {
            var engine = Started();
            var left = new AuctionBidInput(PlayerId.Left, BidMode.KeepMyLast);
            PlaceAs(engine, left, 3);
            engine.Bid(PlayerId.Right, 5).AssertAccepted();
            engine.Execute(left.PassCommand()).AssertAccepted(); // лот ушёл Right

            left.BeginTurn(engine);
            Assert.AreEqual(0, left.Amount, "Новый лот — снова с нуля.");
        }

        [Test]
        public void KeepMyLast_TooManyCoins_StillExplained()
        {
            var engine = Started();
            var left = new AuctionBidInput(PlayerId.Left, BidMode.KeepMyLast);
            PlaceAs(engine, left, 15);
            engine.Bid(PlayerId.Right, 16).AssertAccepted();
            left.BeginTurn(engine);
            left.Add(engine, 5);
            left.Add(engine, 5); // 15 + 10 = 25 при 20 монетах
            Assert.AreEqual(BidProblem.NotEnoughCoins, left.CheckPlace(engine));
        }

        // ---------- Предпросмотр урона ----------

        private static GameEngine Battle(bool preview = true, bool oneClick = false) =>
            StartLeftFirst(new GameRules { Experimental = new ExperimentalRules { DamagePreview = preview, OneClickAttack = oneClick } });

        private static TurnInteraction Select(GameEngine engine, Unit unit)
        {
            var it = new TurnInteraction(PlayerId.Left);
            it.ClickCell(engine, unit.Position);
            Assert.AreEqual(unit.Id, it.SelectedUnit);
            return it;
        }

        [Test]
        public void Preview_Off_IsEmpty()
        {
            var engine = Battle(preview: false);
            var enemy = engine.Spawn(PlayerId.Right, 1, 2);
            var it = Select(engine, engine.State.GetGeneral(PlayerId.Left));
            Assert.IsTrue(it.GetActionPreview(engine, enemy.Position).IsNone);
        }

        [Test]
        public void Preview_Attack_ShowsDamageAndCounter_WithoutChangingState()
        {
            var engine = Battle();
            var general = engine.State.GetGeneral(PlayerId.Left);
            var enemy = engine.Spawn(PlayerId.Right, 1, 2); // HP 3, ATK 4
            var it = Select(engine, general);
            int turn = engine.State.TurnNumber;

            var preview = it.GetActionPreview(engine, enemy.Position);

            var onEnemy = preview.Outcomes.Single(o => o.UnitId == enemy.Id);
            Assert.AreEqual(2, onEnemy.Damage);
            Assert.IsFalse(onEnemy.Dies);
            var onGeneral = preview.Outcomes.Single(o => o.UnitId == general.Id);
            Assert.AreEqual(4, onGeneral.Damage);
            Assert.IsTrue(onGeneral.IsCounter);
            Assert.AreEqual(3, enemy.Hp, "Предпросмотр ничего не меняет.");
            Assert.AreEqual(25, general.Hp);
            Assert.AreEqual(turn, engine.State.TurnNumber);
        }

        [Test]
        public void Preview_Kill_MarksDeath()
        {
            var engine = Battle();
            var mine = engine.Spawn(PlayerId.Left, 3, 2);
            var enemy = engine.Spawn(PlayerId.Right, 4, 2);
            var it = Select(engine, mine);

            var preview = it.GetActionPreview(engine, enemy.Position);

            Assert.IsTrue(preview.Outcomes.Single(o => o.UnitId == enemy.Id).Dies);
            Assert.IsTrue(preview.Outcomes.Single(o => o.UnitId == mine.Id).Dies, "Ответ 4 убивает и моего юнита с 3 HP.");
        }

        [Test]
        public void Preview_Fireball3x3_ShowsEveryoneHit()
        {
            var engine = Battle();
            engine.SetMana(PlayerId.Left, 6);
            var a = engine.Spawn(PlayerId.Right, 5, 2);
            var b = engine.Spawn(PlayerId.Right, 6, 3);
            var far = engine.Spawn(PlayerId.Right, 8, 0);
            var card = engine.GiveCard(PlayerId.Left, CardIds.FireballSquare);
            var it = new TurnInteraction(PlayerId.Left);
            it.ClickCard(engine, card.Id);

            var preview = it.GetActionPreview(engine, P(5, 2));

            CollectionAssert.AreEquivalent(new[] { a.Id, b.Id }, preview.Outcomes.Select(o => o.UnitId).ToArray());
            Assert.IsTrue(preview.Outcomes.All(o => o.Damage == 2));
            Assert.AreEqual(3, far.Hp);
        }

        [Test]
        public void Preview_Heal_CappedAtMax()
        {
            var engine = Battle();
            engine.SetMana(PlayerId.Left, 6);
            var hurt = engine.Spawn(PlayerId.Left, 2, 2);
            hurt.Hp = 1;
            var card = engine.GiveCard(PlayerId.Left, CardIds.HealPoint);
            var it = new TurnInteraction(PlayerId.Left);
            it.ClickCard(engine, card.Id);

            var outcome = it.GetActionPreview(engine, hurt.Position).Outcomes.Single();

            Assert.AreEqual(2, outcome.Heal, "Лечение 3, но до максимума (3) не хватает 2.");
            Assert.AreEqual(3, outcome.HpAfter);
            Assert.AreEqual(1, hurt.Hp);
        }

        // ---------- Атака в один клик ----------

        [Test]
        public void OneClick_Off_NonAdjacentEnemy_DoesNothing()
        {
            var engine = Battle(preview: false, oneClick: false);
            engine.Spawn(PlayerId.Right, 3, 2);
            var it = Select(engine, engine.State.GetGeneral(PlayerId.Left));
            Assert.IsEmpty(it.ClickCellCommands(engine, P(3, 2)));
        }

        [Test]
        public void OneClick_On_ApproachesAndHits()
        {
            var engine = Battle(preview: false, oneClick: true);
            var general = engine.State.GetGeneral(PlayerId.Left);
            var enemy = engine.Spawn(PlayerId.Right, 4, 2); // нужно дойти до (3,2): 3 шага
            var it = Select(engine, general);

            var commands = it.ClickCellCommands(engine, enemy.Position);

            Assert.AreEqual(2, commands.Count);
            Assert.IsInstanceOf<MoveCommand>(commands[0]);
            Assert.IsInstanceOf<AttackCommand>(commands[1]);
            foreach (var command in commands) engine.Execute(command).AssertAccepted();
            Assert.AreEqual(P(3, 2), general.Position);
            Assert.AreEqual(1, enemy.Hp);
        }

        [Test]
        public void OneClick_Adjacent_JustAttacks()
        {
            var engine = Battle(preview: false, oneClick: true);
            var enemy = engine.Spawn(PlayerId.Right, 1, 2);
            var it = Select(engine, engine.State.GetGeneral(PlayerId.Left));
            var commands = it.ClickCellCommands(engine, enemy.Position);
            Assert.AreEqual(1, commands.Count);
            Assert.IsInstanceOf<AttackCommand>(commands[0]);
        }

        [Test]
        public void OneClick_TooFar_NoCommands()
        {
            var engine = Battle(preview: false, oneClick: true);
            var enemy = engine.Spawn(PlayerId.Right, 8, 4);
            var it = Select(engine, engine.State.GetGeneral(PlayerId.Left));
            Assert.IsEmpty(it.ClickCellCommands(engine, enemy.Position));
        }

        [Test]
        public void OneClick_AlreadyMoved_CannotApproach()
        {
            var engine = Battle(preview: false, oneClick: true);
            var general = engine.State.GetGeneral(PlayerId.Left);
            engine.Move(general, 1, 2).AssertAccepted();
            var enemy = engine.Spawn(PlayerId.Right, 5, 2);
            var it = Select(engine, general);
            Assert.IsNull(AttackPlanner.Plan(engine, PlayerId.Left, general.Id, enemy.Id));
            Assert.IsEmpty(it.ClickCellCommands(engine, enemy.Position));
        }

        [Test]
        public void OneClick_Ally_NotPlanned()
        {
            var engine = Battle(preview: false, oneClick: true);
            var ally = engine.Spawn(PlayerId.Left, 4, 2);
            Assert.IsNull(AttackPlanner.Plan(engine, PlayerId.Left, engine.State.GetGeneral(PlayerId.Left).Id, ally.Id));
        }

        [Test]
        public void OneClick_Preview_ShowsApproachCell()
        {
            var engine = Battle(preview: true, oneClick: true);
            var enemy = engine.Spawn(PlayerId.Right, 4, 2);
            var it = Select(engine, engine.State.GetGeneral(PlayerId.Left));
            Assert.AreEqual(P(3, 2), it.GetActionPreview(engine, enemy.Position).Approach);
        }
    }
}
