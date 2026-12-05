using System.IO;
using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.EditorTools;
using Fortuna.Game.Data;
using NUnit.Framework;
using UnityEditor;

namespace Fortuna.Game.Tests
{
    /// <summary>Tools → Game → Setup: создаёт только недостающее, числа не затирает; сброс — отдельно.</summary>
    public class GameSetupTests
    {
        // Своя папка на каждый тест: повторное создание ассетов по только что удалённым путям даёт устаревшие ссылки.
        private string Temp;

        [SetUp]
        public void SetUp() => Temp = "Assets/_Project/Tests/_SetupTemp_" + System.Guid.NewGuid().ToString("N").Substring(0, 8);

        [TearDown]
        public void TearDown()
        {
            if (AssetDatabase.IsValidFolder(Temp)) AssetDatabase.DeleteAsset(Temp);
            AssetDatabase.Refresh();
        }

        [Test]
        public void EmptyFolder_GetsEverything()
        {
            var report = GameSetup.Run(Temp, null);

            Assert.IsTrue(report.Changed);
            var config = AssetDatabase.LoadAssetAtPath<MatchConfig>(Temp + "/MatchConfig.asset");
            Assert.IsNotNull(config);
            Assert.AreEqual(MechanicsProfile.Classic2, config.Profile);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Game.Config.VisualConfig>(Temp + "/VisualConfig.asset"));
            Assert.AreEqual(CardIds.Units.Count, config.Units.Count);
            Assert.AreEqual(CardIds.Abilities.Count, config.AbilityPool.Abilities.Count);
            Assert.IsTrue(config.TryValidate(out var error), error);
        }

        [Test]
        public void CreatedCards_MatchDefaultCards()
        {
            GameSetup.Run(Temp, null);
            var config = AssetDatabase.LoadAssetAtPath<MatchConfig>(Temp + "/MatchConfig.asset");
            var made = config.CreateCatalog();
            foreach (var expected in DefaultCards.CreateCatalog().All.Where(c => c.Id != CardIds.MageMinion))
            {
                var actual = made.Get(expected.Id);
                Assert.AreEqual(expected.ManaCost, actual.ManaCost, expected.Id);
                Assert.AreEqual(expected.Target.Kind, actual.Target.Kind, expected.Id);
                Assert.AreEqual(expected.Area?.GetType(), actual.Area?.GetType(), expected.Id);
                Assert.AreEqual(expected.Effects.Count, actual.Effects.Count, expected.Id);
            }
        }

        [Test]
        public void SecondRun_ChangesNothing()
        {
            GameSetup.Run(Temp, null);
            var second = GameSetup.Run(Temp, null);
            Assert.IsFalse(second.Changed, second.ToString());
        }

        [Test]
        public void SecondRun_KeepsYourNumbers()
        {
            GameSetup.Run(Temp, null);
            var config = AssetDatabase.LoadAssetAtPath<MatchConfig>(Temp + "/MatchConfig.asset");
            var fireball = config.AbilityPool.Abilities.First(c => c.Id == CardIds.FireballPoint);
            config.StartingCoins = 33;
            config.Profile = MechanicsProfile.Experimental;
            config.Experimental.StormStartRound = 9;
            fireball.ManaCost = 5;
            fireball.Effects[0].Amount = 7;
            EditorUtility.SetDirty(config);
            EditorUtility.SetDirty(fireball);
            AssetDatabase.SaveAssets();

            GameSetup.Run(Temp, null);

            config = AssetDatabase.LoadAssetAtPath<MatchConfig>(Temp + "/MatchConfig.asset");
            Assert.AreEqual(33, config.StartingCoins);
            Assert.AreEqual(MechanicsProfile.Experimental, config.Profile);
            Assert.AreEqual(9, config.Experimental.StormStartRound);
            fireball = AssetDatabase.LoadAssetAtPath<CardDefinition>(Temp + "/Cards/FireballPoint.asset");
            Assert.AreEqual(5, fireball.ManaCost);
            Assert.AreEqual(7, fireball.Effects[0].Amount);
        }

        [Test]
        public void MissingCard_IsRecreated_ExistingOnesUntouched()
        {
            GameSetup.Run(Temp, null);
            var mage = AssetDatabase.LoadAssetAtPath<CardDefinition>(Temp + "/Cards/Mage.asset");
            mage.ManaCost = 9;
            EditorUtility.SetDirty(mage);
            AssetDatabase.SaveAssets();
            AssetDatabase.DeleteAsset(Temp + "/Cards/HealBoard.asset");

            var report = GameSetup.Run(Temp, null);

            CollectionAssert.Contains(report.Created, "HealBoard.asset");
            Assert.AreEqual(9, AssetDatabase.LoadAssetAtPath<CardDefinition>(Temp + "/Cards/Mage.asset").ManaCost);
        }

        [Test]
        public void Reset_RestoresDefaults_KeepsReferences()
        {
            GameSetup.Run(Temp, null);
            var config = AssetDatabase.LoadAssetAtPath<MatchConfig>(Temp + "/MatchConfig.asset");
            config.StartingCoins = 99;
            config.Profile = MechanicsProfile.Experimental;
            AssetDatabase.LoadAssetAtPath<CardDefinition>(Temp + "/Cards/Mage.asset").ManaCost = 1;

            GameSetup.ResetToDefaults(Temp);

            config = AssetDatabase.LoadAssetAtPath<MatchConfig>(Temp + "/MatchConfig.asset");
            Assert.AreEqual(20, config.StartingCoins);
            Assert.AreEqual(MechanicsProfile.Classic2, config.Profile);
            Assert.AreEqual(5, AssetDatabase.LoadAssetAtPath<CardDefinition>(Temp + "/Cards/Mage.asset").ManaCost);
            Assert.AreEqual(CardIds.Units.Count, config.Units.Count);
            Assert.IsNotNull(config.AbilityPool);
        }

        [Test]
        public void ProjectData_Setup_IsNoOp_AndKeepsProjectNumbers()
        {
            var before = AssetDatabase.LoadAssetAtPath<MatchConfig>(GameSetup.DataFolder + "/MatchConfig.asset");
            int coins = before.StartingCoins;
            var report = GameSetup.Run(GameSetup.DataFolder, null);
            Assert.IsFalse(report.Changed, report.ToString());
            Assert.AreEqual(coins, AssetDatabase.LoadAssetAtPath<MatchConfig>(GameSetup.DataFolder + "/MatchConfig.asset").StartingCoins);
        }
    }
}
