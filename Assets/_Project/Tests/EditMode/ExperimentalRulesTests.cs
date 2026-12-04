using System;
using System.Linq;
using System.Reflection;
using Fortuna.Core.Match;
using NUnit.Framework;

namespace Fortuna.Core.Tests
{
    /// <summary>FIXES_v2 этап 1: переключатели, профили, «всё выключено = как раньше».</summary>
    public class ExperimentalRulesTests
    {
        private static readonly string[] RuleSwitches =
        {
            "Storm", "Shrink", "ReturnUnitCardOnDeath", "MageFewerMinions", "MinionsWait", "MageCrossOnly",
            "Overheal", "OccupyKilledCell", "SecretLots", "RoundGrowth", "Perks",
        };

        private static readonly string[] UiSwitches = { "DamagePreview", "OneClickAttack", "CardZoom", "OpponentDeckButton", "GameFeel" };

        private static bool Get(ExperimentalRules r, string field) => (bool)typeof(ExperimentalRules).GetField(field).GetValue(r);

        [Test]
        public void Default_IsClassic_EverythingOff()
        {
            var rules = new MatchRules();
            Assert.IsFalse(rules.Experimental.AnyRuleChange);
            foreach (var name in RuleSwitches.Concat(UiSwitches)) Assert.IsFalse(Get(rules.Experimental, name), name);
            Assert.AreEqual(BidMode.FromZero, rules.Experimental.BidMode);
        }

        [Test]
        public void WithAllOn_TurnsEverythingOn_AndKeepsNumbers()
        {
            var custom = new ExperimentalRules { StormStartRound = 9, OverhealCap = 5, ShrinkMode = ShrinkMode.Damage };

            var on = custom.WithAllOn();

            foreach (var name in RuleSwitches.Concat(UiSwitches)) Assert.IsTrue(Get(on, name), name);
            Assert.AreEqual(BidMode.KeepMyLast, on.BidMode);
            Assert.AreEqual(9, on.StormStartRound);
            Assert.AreEqual(5, on.OverhealCap);
            Assert.AreEqual(ShrinkMode.Damage, on.ShrinkMode, "Режим сужения — число настройки, профиль его не меняет.");
            Assert.IsFalse(custom.Storm, "Исходные настройки не изменились.");
        }

        [Test]
        public void WithAllOff_TurnsEverythingOff()
        {
            var off = new ExperimentalRules().WithAllOn().WithAllOff();
            foreach (var name in RuleSwitches.Concat(UiSwitches)) Assert.IsFalse(Get(off, name), name);
            Assert.AreEqual(BidMode.FromZero, off.BidMode);
            Assert.IsFalse(off.AnyRuleChange);
        }

        [TestCase("Storm")]
        [TestCase("Shrink")]
        [TestCase("ReturnUnitCardOnDeath")]
        [TestCase("MageFewerMinions")]
        [TestCase("MinionsWait")]
        [TestCase("MageCrossOnly")]
        [TestCase("Overheal")]
        [TestCase("OccupyKilledCell")]
        [TestCase("SecretLots")]
        [TestCase("RoundGrowth")]
        [TestCase("Perks")]
        public void EachRuleSwitch_CountsAsRuleChange(string field)
        {
            var rules = new ExperimentalRules();
            typeof(ExperimentalRules).GetField(field).SetValue(rules, true);
            Assert.IsTrue(rules.AnyRuleChange);
        }

        [Test]
        public void KeepMyLast_CountsAsRuleChange()
        {
            Assert.IsTrue(new ExperimentalRules { BidMode = BidMode.KeepMyLast }.AnyRuleChange);
        }

        [Test]
        public void UiSwitches_DoNotChangeRules()
        {
            var rules = new ExperimentalRules { DamagePreview = true, OneClickAttack = true, CardZoom = true, OpponentDeckButton = true, GameFeel = true };
            Assert.IsFalse(rules.AnyRuleChange);
        }

        [Test]
        public void Clone_IsIndependent()
        {
            var original = new ExperimentalRules();
            var copy = original.Clone();
            copy.Storm = true;
            Assert.IsFalse(original.Storm);
        }

        [TestCase(nameof(ExperimentalRules.StormStartRound), 0)]
        [TestCase(nameof(ExperimentalRules.ShrinkCount), 3)]
        [TestCase(nameof(ExperimentalRules.ShrinkCount), -1)]
        [TestCase(nameof(ExperimentalRules.ShrinkRound1), 0)]
        [TestCase(nameof(ExperimentalRules.PerkChoices), 0)]
        [TestCase(nameof(ExperimentalRules.OverhealCap), -1)]
        [TestCase(nameof(ExperimentalRules.LoserBonusCoins), -1)]
        public void InvalidNumbers_Rejected(string field, int value)
        {
            var rules = new ExperimentalRules();
            typeof(ExperimentalRules).GetField(field).SetValue(rules, value);
            Assert.Throws<InvalidOperationException>(rules.Validate);
        }

        [Test]
        public void SecondShrink_MustBeAfterFirst()
        {
            var rules = new ExperimentalRules { ShrinkCount = 2, ShrinkRound1 = 14, ShrinkRound2 = 12 };
            Assert.Throws<InvalidOperationException>(rules.Validate);
            rules.ShrinkCount = 1; // второй не используется — порядок не важен
            Assert.DoesNotThrow(rules.Validate);
        }

        [Test]
        public void MatchRules_ValidatesExperimental()
        {
            var rules = new MatchRules { Experimental = new ExperimentalRules { StormStartRound = 0 } };
            Assert.Throws<InvalidOperationException>(rules.Validate);
            Assert.Throws<InvalidOperationException>(new MatchRules { Experimental = null }.Validate);
        }

        [Test]
        public void ClassicMatch_IsIdenticalWithExplicitAllOff()
        {
            // «Всё выключено = как сейчас»: явный профиль Classic не отличается от правил по умолчанию.
            var plain = BotMatch.Play(BotMatch.Rules(), seed: 21);
            var explicitOff = BotMatch.Play(BotMatch.Rules(new ExperimentalRules().WithAllOn().WithAllOff()), seed: 21);

            Assert.IsTrue(plain.Finished);
            CollectionAssert.AreEqual(plain.Events, explicitOff.Events);
        }

        [Test]
        public void BotMatches_FinishInClassic_ManySeeds()
        {
            foreach (var seed in Enumerable.Range(1, 8))
            {
                var result = BotMatch.Play(BotMatch.Rules(), seed);
                Assert.IsTrue(result.Finished, $"seed {seed}: матч не закончился за {result.Steps} шагов");
                Assert.IsNotNull(result.Match.State.Winner, $"seed {seed}");
            }
        }

        [Test]
        public void BotMatches_FinishInExperimental_ManySeeds()
        {
            // Этап 1: механик в правилах ещё нет, но прогон закрепляет, что профиль Experimental не ломает партию.
            foreach (var seed in Enumerable.Range(1, 8))
            {
                var result = BotMatch.Play(BotMatch.Rules(new ExperimentalRules().WithAllOn()), seed);
                Assert.IsTrue(result.Finished, $"seed {seed}: матч не закончился за {result.Steps} шагов");
            }
        }
    }
}
