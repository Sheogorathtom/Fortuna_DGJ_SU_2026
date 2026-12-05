using System.Linq;
using Fortuna.AI;
using Fortuna.Core;
using Fortuna.Core.Auction;
using Fortuna.Core.Cards;
using Fortuna.Core.Effects;
using Fortuna.Core.Match;
using Fortuna.Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Fortuna.Game.Tests
{
    /// <summary>Конфиги из инспектора → POCO ядра: настоящие ассеты из Data и изменения чисел доходят до правил.</summary>
    public class MatchConfigTests
    {
        private const string ConfigPath = "Assets/_Project/Data/MatchConfig.asset";

        private static MatchConfig LoadConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<MatchConfig>(ConfigPath);
            Assert.IsNotNull(config, $"Нет {ConfigPath}");
            return config;
        }

        [Test]
        public void ProjectConfig_IsValid_AndMatchesGddDefaults()
        {
            var rules = LoadConfig().ToMatchRules();
            var defaults = new MatchRules();

            Assert.AreEqual(defaults.WinsNeeded, rules.WinsNeeded);
            Assert.AreEqual(defaults.Round1First, rules.Round1First);
            Assert.AreEqual(AuctionMode.Free, rules.Auction.Mode, "По умолчанию аукцион свободный.");
            Assert.AreEqual(defaults.Auction.StartingCoins, rules.Auction.StartingCoins);
            Assert.AreEqual(defaults.Auction.CardsPerPlayer, rules.Auction.CardsPerPlayer);
            CollectionAssert.AreEquivalent(defaults.Auction.UnitTypes, rules.Auction.UnitTypes);
            CollectionAssert.AreEquivalent(defaults.Auction.AbilityPool, rules.Auction.AbilityPool);
            Assert.AreEqual(defaults.Auction.AbilitiesPerAuction, rules.Auction.AbilitiesPerAuction);
            Assert.AreEqual(defaults.Battle.MaxMana, rules.Battle.MaxMana);
            Assert.AreEqual(defaults.Battle.GeneralStats.MaxHp, rules.Battle.GeneralStats.MaxHp);
        }

        /// <summary>Ассеты карт совпадают с картами ядра по умолчанию (тесты ядра проверяют те же числа).</summary>
        [Test]
        public void CardAssets_MatchDefaultCards()
        {
            var fromAssets = LoadConfig().CreateCatalog();
            var defaults = DefaultCards.CreateCatalog();

            CollectionAssert.AreEquivalent(defaults.All.Select(c => c.Id), fromAssets.All.Select(c => c.Id));
            foreach (var expected in defaults.All)
            {
                var actual = fromAssets.Get(expected.Id);
                string id = expected.Id;
                Assert.AreEqual(expected.ManaCost, actual.ManaCost, id);
                Assert.AreEqual(expected.Kind, actual.Kind, id);
                Assert.AreEqual(expected.Target.Kind, actual.Target.Kind, id);
                Assert.AreEqual(expected.Area?.GetType(), actual.Area?.GetType(), id);
                if (expected.Kind == CardKind.Unit)
                {
                    Assert.AreEqual(expected.UnitStats.MaxHp, actual.UnitStats.MaxHp, id);
                    Assert.AreEqual(expected.UnitStats.Attack, actual.UnitStats.Attack, id);
                    Assert.AreEqual(expected.UnitStats.MoveRange, actual.UnitStats.MoveRange, id);
                }
                CollectionAssert.AreEqual(expected.Effects.Select(Describe), actual.Effects.Select(Describe), id);
            }
        }

        [Test]
        public void InspectorValues_ReachCoreRules()
        {
            var config = Object.Instantiate(LoadConfig());
            try
            {
                config.WinsNeeded = 3;
                config.Round1First = PlayerId.Right;
                config.AuctionMode = AuctionMode.Restricted;
                config.StartingCoins = 15;
                config.MaxMana = 8;
                config.GeneralHp = 30;
                config.AuctionBot.Aggression = 2;
                config.HandSize = 5;

                var rules = config.ToMatchRules();
                Assert.AreEqual(3, rules.WinsNeeded);
                Assert.AreEqual(PlayerId.Right, rules.FirstInRound(1));
                Assert.AreEqual(AuctionMode.Restricted, rules.Auction.Mode);
                Assert.AreEqual(8, rules.Battle.MaxMana);
                Assert.AreEqual(5, rules.Battle.HandSize);

                var match = new MatchEngine(rules, 3);
                match.Start();
                Assert.AreEqual(15, match.Auction.State.Get(PlayerId.Left).Coins);
                Assert.AreEqual(PlayerId.Right, match.Auction.State.LotOpener);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void TurnLimit_OffByDefault_OnWithCheckbox()
        {
            Assert.AreEqual(4, LoadConfig().HandSize, "В руке 4 карты (итерация 2).");
            Assert.IsFalse(LoadConfig().TurnLimitEnabled, "По умолчанию бой без лимита ходов.");
            Assert.AreEqual(0, LoadConfig().ToBattleRules().TurnLimit);

            var config = Object.Instantiate(LoadConfig());
            try
            {
                config.TurnLimit = 24;
                Assert.AreEqual(0, config.ToBattleRules().TurnLimit, "Без галочки число не действует.");
                config.TurnLimitEnabled = true;
                Assert.AreEqual(24, config.ToBattleRules().TurnLimit);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void ChangedCardAsset_ChangesCoreCard()
        {
            var config = Object.Instantiate(LoadConfig());
            var minion = Object.Instantiate(config.Units.First(c => c.Id == CardIds.Minion));
            try
            {
                minion.ManaCost = 1;
                minion.Attack = 9;
                config.Units[config.Units.FindIndex(c => c.Id == CardIds.Minion)] = minion;

                var card = config.ToMatchRules().Battle.Cards.Get(CardIds.Minion);
                Assert.AreEqual(1, card.ManaCost);
                Assert.AreEqual(9, card.UnitStats.Attack);
            }
            finally
            {
                Object.DestroyImmediate(minion);
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void InvalidConfig_IsReported()
        {
            var config = Object.Instantiate(LoadConfig());
            try
            {
                config.AbilitiesPerAuction = config.AbilityPool.Abilities.Count + 1;
                Assert.IsFalse(config.TryValidate(out var error));
                Assert.IsNotEmpty(error);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        /// <summary>Полный матч ботами на настоящем конфиге проекта.</summary>
        [Test]
        public void FullMatch_OnProjectConfig_Finishes()
        {
            var config = LoadConfig();
            var rules = config.ToMatchRules();
            var bidder = new ValueAuctionBidder(rules.Battle.Cards, config.AuctionBot);
            var battleBot = new GreedyBot(config.BattleBot);
            var match = new MatchEngine(rules, 7);
            match.Start();

            for (int step = 0; step < 20000 && match.State.Phase != MatchPhase.Over; step++)
            {
                switch (match.State.Phase)
                {
                    case MatchPhase.Auction:
                        Assert.IsTrue(match.Execute(bidder.ChooseAction(match.Auction, match.Auction.State.ToAct)).IsAccepted);
                        break;
                    case MatchPhase.AuctionComplete:
                        match.BeginBattle();
                        break;
                    case MatchPhase.Battle:
                        Assert.IsTrue(match.Execute(battleBot.ChooseAction(match.Battle, match.Battle.State.CurrentPlayer)).IsAccepted);
                        break;
                    case MatchPhase.RoundComplete:
                        match.NextRound();
                        break;
                    case MatchPhase.PerkChoice:
                        Assert.IsNotNull(match.ChoosePerk(PerkChooser.Choose(match.State.PerkOptions)));
                        break;
                }
            }

            Assert.AreEqual(MatchPhase.Over, match.State.Phase);
        }

        private static string Describe(IEffect effect)
        {
            switch (effect)
            {
                case DamageEffect d: return $"Damage {d.Amount}";
                case HealEffect h: return $"Heal {h.Amount}";
                case StunEffect s: return $"Stun {s.Turns}";
                case SummonEffect m: return $"Summon {m.Stats.DefinitionId} {m.Stats.MaxHp}/{m.Stats.Attack}/{m.Stats.MoveRange} {m.ActsImmediately}";
                default: return effect.GetType().Name;
            }
        }
    }
}
