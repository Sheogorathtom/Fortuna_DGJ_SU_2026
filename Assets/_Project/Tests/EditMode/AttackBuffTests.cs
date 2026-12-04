using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Effects;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Turns;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>
    /// Итерация 2 §2.4: баф атаки +2 (2 маны) и +3 (3 маны). Один юнит, свой или вражеский, не генерал;
    /// растёт только атака, до конца боя, бафы складываются.
    /// </summary>
    public class AttackBuffTests
    {
        private static GameEngine Setup()
        {
            var engine = StartLeftFirst();
            engine.SetMana(PlayerId.Left, 6);
            return engine;
        }

        [Test]
        public void Buff2_OwnUnit_AttackUp_HpSame_CostsTwoMana()
        {
            var engine = Setup();
            var unit = engine.Spawn(PlayerId.Left, 3, 2);

            var result = engine.CastNew(PlayerId.Left, CardIds.BuffAttack2, 3, 2);

            result.AssertAccepted();
            Assert.AreEqual(Minion.Attack + 2, unit.Attack);
            Assert.AreEqual(Minion.MaxHp, unit.Hp);
            Assert.AreEqual(Minion.MaxHp, unit.MaxHp);
            Assert.AreEqual(4, engine.State.GetPlayer(PlayerId.Left).Mana);
            var changed = result.Events.OfType<UnitAttackChanged>().Single();
            Assert.AreEqual(2, changed.Delta);
            Assert.AreEqual(unit.Attack, changed.AttackAfter);
        }

        [Test]
        public void Buff3_CostsThreeMana_AndEnemyUnitIsAllowed()
        {
            var engine = Setup();
            var enemy = engine.Spawn(PlayerId.Right, 5, 2);

            engine.CastNew(PlayerId.Left, CardIds.BuffAttack3, 5, 2).AssertAccepted();

            Assert.AreEqual(Minion.Attack + 3, enemy.Attack);
            Assert.AreEqual(3, engine.State.GetPlayer(PlayerId.Left).Mana);
        }

        [TestCase(PlayerId.Left)]
        [TestCase(PlayerId.Right)]
        public void Generals_CannotBeBuffed(PlayerId owner)
        {
            var engine = Setup();
            var general = engine.State.GetGeneral(owner);
            var card = engine.GiveCard(PlayerId.Left, CardIds.BuffAttack2);

            engine.Execute(PlayCardCommand.Cast(PlayerId.Left, card.Id, general.Position)).AssertRejected(RuleViolation.InvalidTarget);
            Assert.AreEqual(engine.Rules.GeneralStats.Attack, general.Attack);
            Assert.AreEqual(6, engine.State.GetPlayer(PlayerId.Left).Mana);
        }

        [Test]
        public void EmptyCell_IsNotATarget()
        {
            var engine = Setup();
            var card = engine.GiveCard(PlayerId.Left, CardIds.BuffAttack2);
            engine.Execute(PlayCardCommand.Cast(PlayerId.Left, card.Id, P(4, 4))).AssertRejected(RuleViolation.InvalidTarget);
        }

        [Test]
        public void Buffs_Stack_AndLastUntilBattleEnds()
        {
            var engine = Setup();
            var unit = engine.Spawn(PlayerId.Left, 3, 2);

            engine.CastNew(PlayerId.Left, CardIds.BuffAttack2, 3, 2).AssertAccepted();
            engine.CastNew(PlayerId.Left, CardIds.BuffAttack3, 3, 2).AssertAccepted();
            for (int i = 0; i < 6; i++) engine.EndTurn().AssertAccepted();

            Assert.AreEqual(Minion.Attack + 5, unit.Attack);
        }

        [Test]
        public void BuffedAttack_IsUsedInCombat()
        {
            var engine = Setup();
            var attacker = engine.Spawn(PlayerId.Left, 3, 2, new UnitStats("tank", 10, 1, 2));
            var target = engine.Spawn(PlayerId.Right, 4, 2, new UnitStats("dummy", 10, 0, 2));

            engine.CastNew(PlayerId.Left, CardIds.BuffAttack3, 3, 2).AssertAccepted();
            engine.Attack(attacker, target).AssertAccepted();

            Assert.AreEqual(10 - 4, target.Hp, "1 + 3 урона.");
        }

        [Test]
        public void Effect_SkipsGeneralsInArea()
        {
            var engine = Setup();
            var general = engine.State.GetGeneral(PlayerId.Left);
            var context = new GameContext(engine.State, engine.Rules, TurnSystem.CreateDefault(), new List<IGameEvent>());

            new AttackBuffEffect(3).Apply(new EffectContext(context, PlayerId.Left, UnitId.None, new[] { general.Position }));

            Assert.AreEqual(engine.Rules.GeneralStats.Attack, general.Attack);
        }

        [Test]
        public void Bot_BuffsOwnUnit_NotEnemy()
        {
            var buffs = Enumerable.Repeat(CardIds.BuffAttack2, 7).ToArray();
            var engine = GameEngine.CreateNew(new GameRules(), Seed);
            engine.StartBattle(new BattleSetup(PlayerId.Right, buffs, buffs));
            var mine = engine.Spawn(PlayerId.Right, 6, 2);
            var theirs = engine.Spawn(PlayerId.Left, 2, 2);
            var bot = new Fortuna.AI.GreedyBot(new Fortuna.AI.BotWeights());

            var action = bot.ChooseAction(engine, PlayerId.Right);
            Assert.IsInstanceOf<PlayCardCommand>(action);
            engine.Execute(action).AssertAccepted();

            Assert.AreEqual(Minion.Attack + 2, mine.Attack);
            Assert.AreEqual(Minion.Attack, theirs.Attack);
        }

        [Test]
        public void Clone_KeepsBuffedAttack()
        {
            var engine = Setup();
            var unit = engine.Spawn(PlayerId.Left, 3, 2);
            engine.CastNew(PlayerId.Left, CardIds.BuffAttack2, 3, 2).AssertAccepted();

            Assert.AreEqual(unit.Attack, engine.State.Clone().GetUnit(unit.Id).Attack);
        }
    }
}
