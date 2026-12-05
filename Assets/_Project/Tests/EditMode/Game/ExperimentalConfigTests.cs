using Fortuna.Core.Match;
using Fortuna.Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Fortuna.Game.Tests
{
    /// <summary>FIXES_v2 этап 1: профиль и переключатели из Inspector → ExperimentalRules ядра.</summary>
    public class ExperimentalConfigTests
    {
        private const string ConfigPath = "Assets/_Project/Data/MatchConfig.asset";

        private static MatchConfig Load()
        {
            var config = AssetDatabase.LoadAssetAtPath<MatchConfig>(ConfigPath);
            Assert.IsNotNull(config);
            return config;
        }

        [Test]
        public void ProjectConfig_IsExperimental_AndRulesChanged()
        {
            var config = Load();
            Assert.AreEqual(MechanicsProfile.Classic2, config.Profile, "Проектный профиль — Classic2 (основной).");
            Assert.IsTrue(config.ToExperimentalRules().AnyRuleChange);
            Assert.IsTrue(config.ToMatchRules().Experimental.AnyRuleChange);
        }

        [Test]
        public void Classic_IgnoresCheckboxes()
        {
            var config = Object.Instantiate(Load());
            try
            {
                config.Experimental.Storm = true;
                config.Experimental.Overheal = true;
                config.Profile = MechanicsProfile.Classic;
                Assert.IsFalse(config.ToExperimentalRules().Storm);
                Assert.IsFalse(config.ToExperimentalRules().Overheal);
            }
            finally { Object.DestroyImmediate(config); }
        }

        [Test]
        public void Experimental_TurnsEverythingOn_WithConfiguredNumbers()
        {
            var config = Object.Instantiate(Load());
            try
            {
                config.Experimental.StormStartRound = 10;
                config.Experimental.ShrinkMode = ShrinkMode.Death;
                config.Profile = MechanicsProfile.Experimental;
                var rules = config.ToExperimentalRules();
                Assert.IsTrue(rules.Storm && rules.Shrink && rules.Overheal && rules.SecretLots && rules.Perks && rules.RoundGrowth);
                Assert.AreEqual(BidMode.KeepMyLast, rules.BidMode);
                Assert.AreEqual(10, rules.StormStartRound);
                Assert.AreEqual(ShrinkMode.Death, rules.ShrinkMode);
            }
            finally { Object.DestroyImmediate(config); }
        }

        [Test]
        public void Custom_UsesCheckboxesIndividually()
        {
            var config = Object.Instantiate(Load());
            try
            {
                config.Profile = MechanicsProfile.Custom;
                config.Experimental.Storm = true;
                config.Experimental.MageFewerMinions = true;
                config.Experimental.Shrink = false;
                config.Experimental.Overheal = false;
                var rules = config.ToExperimentalRules();
                Assert.IsTrue(rules.Storm);
                Assert.IsTrue(rules.MageFewerMinions);
                Assert.IsFalse(rules.Shrink);
                Assert.IsFalse(rules.Overheal);
            }
            finally { Object.DestroyImmediate(config); }
        }

        [Test]
        public void ProjectConfig_ExperimentalMatchRules_AreValid()
        {
            var config = Object.Instantiate(Load());
            try
            {
                config.Profile = MechanicsProfile.Experimental;
                Assert.IsTrue(config.TryValidate(out var error), error);
            }
            finally { Object.DestroyImmediate(config); }
        }

        [Test]
        public void InvalidExperimentalNumber_IsReported()
        {
            var config = Object.Instantiate(Load());
            try
            {
                config.Profile = MechanicsProfile.Custom;
                config.Experimental.ShrinkCount = 3;
                Assert.IsFalse(config.TryValidate(out var error));
                StringAssert.Contains("Сужение", error);
            }
            finally { Object.DestroyImmediate(config); }
        }

        [Test]
        public void LogDefaults_AreSane()
        {
            var config = Load();
            Assert.IsTrue(config.LogEnabled);
            Assert.AreEqual(3f, config.AuctionTargetMinutes);
            Assert.AreEqual(6f, config.BattleTargetMinutes);
            Assert.AreEqual(8f, config.BattleMaxMinutes);
        }
    }
}
