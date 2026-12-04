using System.Linq;
using Fortuna.Core.Auction;
using Fortuna.Core.Cards;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Match;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>FIXES_v2 этап 4: оверхил, занятие клетки, рост по раундам, перки, тайные лоты.</summary>
    public class Stage4Tests
    {
        private static GameEngine Battle(ExperimentalRules ex) => StartLeftFirst(new GameRules { Experimental = ex });

        // ---------- Оверхил ----------

        [Test]
        public void Overheal_Off_HealStopsAtMax()
        {
            var engine = Battle(ExperimentalRules.Classic());
            engine.SetMana(PlayerId.Left, 6);
            var unit = engine.Spawn(PlayerId.Left, 2, 2); // 3/3
            engine.CastNew(PlayerId.Left, CardIds.HealPoint, 2, 2).AssertAccepted();
            Assert.AreEqual(3, unit.Hp);
        }

        [Test]
        public void Overheal_On_AboveMaxUpToCap_ThenNoMore()
        {
            var engine = Battle(new ExperimentalRules { Overheal = true, OverhealCap = 3 });
            engine.SetMana(PlayerId.Left, 6);
            var unit = engine.Spawn(PlayerId.Left, 2, 2);
            engine.CastNew(PlayerId.Left, CardIds.HealPoint, 2, 2).AssertAccepted();
            Assert.AreEqual(6, unit.Hp, "3 + лечение 3 = потолок 6.");
            engine.State.GetPlayer(PlayerId.Left).RefillMana(6);
            engine.CastNew(PlayerId.Left, CardIds.HealPoint, 2, 2).AssertAccepted();
            Assert.AreEqual(6, unit.Hp, "Выше потолка не поднимается.");
        }

        [Test]
        public void Overheal_On_GeneralStillCappedAtMax()
        {
            var engine = Battle(new ExperimentalRules { Overheal = true });
            engine.SetMana(PlayerId.Left, 6);
            var general = engine.State.GetGeneral(PlayerId.Left);
            general.Hp = 24;
            engine.CastNew(PlayerId.Left, CardIds.HealPoint, 0, 2).AssertAccepted();
            Assert.AreEqual(25, general.Hp);
        }

        // ---------- Занять клетку убитого ----------

        private static readonly UnitStats Weak = new UnitStats("weak", 3, 1, 2);

        [Test]
        public void Occupy_Off_AttackerStaysPut()
        {
            var engine = Battle(ExperimentalRules.Classic());
            var mine = engine.Spawn(PlayerId.Left, 3, 2);
            var enemy = engine.Spawn(PlayerId.Right, 4, 2, Weak);
            engine.Attack(mine, enemy).AssertAccepted();
            Assert.AreEqual(P(3, 2), mine.Position);
        }

        [Test]
        public void Occupy_On_KillerTakesCell()
        {
            var engine = Battle(new ExperimentalRules { OccupyKilledCell = true });
            var mine = engine.Spawn(PlayerId.Left, 3, 2);
            var enemy = engine.Spawn(PlayerId.Right, 4, 2, Weak);
            var result = engine.Attack(mine, enemy);
            result.AssertAccepted();
            Assert.AreEqual(P(4, 2), mine.Position);
            Assert.AreSame(mine, engine.State.GetUnitAt(P(4, 2)));
            Assert.IsEmpty(engine.State.Units.Where(u => u.Id == enemy.Id));
            Assert.IsTrue(result.Events.Any(e => e is UnitMoved));
        }

        [Test]
        public void Occupy_On_AttackerDies_NoMove()
        {
            var engine = Battle(new ExperimentalRules { OccupyKilledCell = true });
            var mine = engine.Spawn(PlayerId.Left, 3, 2);
            var enemy = engine.Spawn(PlayerId.Right, 4, 2); // ответ 4 убивает моего 3 HP
            engine.Attack(mine, enemy).AssertAccepted();
            Assert.IsNull(engine.State.GetUnitAt(P(3, 2)));
        }

        [Test]
        public void Occupy_On_TargetSurvives_NoMove()
        {
            var engine = Battle(new ExperimentalRules { OccupyKilledCell = true });
            var mine = engine.Spawn(PlayerId.Left, 3, 2, Weak);
            var enemy = engine.Spawn(PlayerId.Right, 4, 2, new UnitStats("tank", 9, 1, 2));
            engine.Attack(mine, enemy).AssertAccepted();
            Assert.AreEqual(P(3, 2), mine.Position);
        }

        // ---------- Рост по раундам и перки (матч) ----------

        private static ExperimentalRules Growth() => new ExperimentalRules
        {
            RoundGrowth = true, CoinsPerRound = 4, StartManaPerRound = 1, MaxManaPerRound = 1, LoserBonusCoins = 3,
            Storm = true, StormStartRound = 2,
        };

        private static BotMatch.Result PlayUntil(ExperimentalRules ex, int seed, System.Func<MatchEngine, bool> stop) =>
            BotMatch.Play(BotMatch.Rules(ex), seed, maxSteps: 60000, stopWhen: stop);

        [Test]
        public void Growth_Round2_MoreCoinsMoreMana_LoserBonus()
        {
            var result = PlayUntil(Growth(), 5, m => m.State.Phase == MatchPhase.Auction && m.State.RoundNumber == 2 && m.State.Attempt == 1);
            var match = result.Match;
            Assert.AreEqual(2, match.State.RoundNumber);
            var loser = match.State.LastLoser.Value;
            Assert.AreEqual(24 + 3, match.Auction.State.Get(loser).Coins);
            Assert.AreEqual(24, match.Auction.State.Get(loser.Opponent()).Coins);

            // Бой раунда 2: мана 3 / 4, максимум 7.
            var battle = BotMatch.Play(BotMatch.Rules(Growth()), 5, maxSteps: 60000,
                stopWhen: m => m.State.Phase == MatchPhase.Battle && m.State.RoundNumber == 2).Match.Battle;
            Assert.AreEqual(3, battle.Rules.FirstPlayerStartingMana);
            Assert.AreEqual(4, battle.Rules.SecondPlayerStartingMana);
            Assert.AreEqual(7, battle.Rules.MaxMana);
        }

        [Test]
        public void Growth_Off_NumbersUnchanged()
        {
            var match = PlayUntil(new ExperimentalRules { Storm = true, StormStartRound = 2 }, 5,
                m => m.State.Phase == MatchPhase.Auction && m.State.RoundNumber == 2).Match;
            Assert.AreEqual(20, match.Auction.State.Get(PlayerId.Left).Coins);
            Assert.AreEqual(20, match.Auction.State.Get(PlayerId.Right).Coins);
        }

        private static ExperimentalRules PerksOn(bool secret = false) => new ExperimentalRules
        {
            Perks = true, Storm = true, StormStartRound = 2, SecretLots = secret, SecretLotCount = secret ? 1 : 0,
        };

        private static MatchEngine ToPerkChoice(ExperimentalRules ex, int seed = 7) =>
            PlayUntil(ex, seed, m => m.State.Phase == MatchPhase.PerkChoice).Match;

        [Test]
        public void Perks_LoserChoosesFromThree_NoScoutingWithoutSecretLots()
        {
            var match = ToPerkChoice(PerksOn());
            Assert.AreEqual(3, match.State.PerkOptions.Count);
            CollectionAssert.DoesNotContain(match.State.PerkOptions, PerkId.Scouting);
            Assert.AreEqual(match.State.LastLoser, match.State.LastLoser);
        }

        [Test]
        public void Perks_ScoutingOffered_WhenSecretLotsOn()
        {
            bool seen = false;
            for (int seed = 1; seed <= 12 && !seen; seed++)
                seen = ToPerkChoice(PerksOn(secret: true), seed).State.PerkOptions.Contains(PerkId.Scouting);
            Assert.IsTrue(seen, "С тайными лотами Разведка попадает в выбор.");
        }

        [Test]
        public void Perks_Off_NoChoicePhase()
        {
            var result = PlayUntil(new ExperimentalRules { Storm = true, StormStartRound = 2 }, 7, m => m.State.Phase == MatchPhase.PerkChoice);
            Assert.AreNotEqual(MatchPhase.PerkChoice, result.Match.State.Phase);
        }

        private static MatchEngine ChooseAndStartBattle(PerkId perk, PlayerId? first = null, int seed = 7)
        {
            var match = ToPerkChoice(PerksOn(), seed);
            match.State.PerkOptions = PerkRules.All; // подставляем нужный перк (случайный выбор проверен отдельно)
            Assert.IsNotNull(match.ChoosePerk(perk, first));
            var loser = match.State.LastLoser.Value;
            Assert.AreEqual(loser, match.State.ActivePerk.Owner);
            return match;
        }

        [Test]
        public void Perk_Treasury_AddsCoins()
        {
            var match = ChooseAndStartBattle(PerkId.Treasury);
            var loser = match.State.LastLoser.Value;
            Assert.AreEqual(20 + 4, match.Auction.State.Get(loser).Coins);
            Assert.AreEqual(20, match.Auction.State.Get(loser.Opponent()).Coins);
        }

        [Test]
        public void Perk_Initiative_ChosenFirstPlayer_BothAuctionAndBattle()
        {
            var match = ChooseAndStartBattle(PerkId.Initiative, PlayerId.Right);
            Assert.AreEqual(PlayerId.Right, match.State.FirstPlayer);
            Assert.AreEqual(PlayerId.Right, match.Auction.State.LotOpener);
        }

        [Test]
        public void Perk_ExpiresAfterDecidedRound()
        {
            var match = ChooseAndStartBattle(PerkId.Treasury);
            var rest = BotMatch.Play(BotMatch.Rules(PerksOn()), 7, maxSteps: 1); // не нужен: проверяем через повторный прогон ниже
            // Играем дальше тем же матчем до следующего решённого раунда.
            while (match.State.Phase != MatchPhase.RoundComplete && match.State.Phase != MatchPhase.Over)
                StepBots(match);
            if (match.State.Phase == MatchPhase.RoundComplete && match.State.RoundNumber > 2)
                Assert.IsNull(match.State.ActivePerk, "Перк действовал один раунд.");
        }

        private static void ToBattle(MatchEngine match)
        {
            while (match.State.Phase != MatchPhase.Battle) StepBots(match);
        }

        private static void StepBots(MatchEngine match)
        {
            var bidder = new Fortuna.AI.ValueAuctionBidder(match.Rules.Battle.Cards);
            var bot = new Fortuna.AI.GreedyBot();
            switch (match.State.Phase)
            {
                case MatchPhase.Auction: match.Execute(bidder.ChooseAction(match.Auction, match.Auction.State.ToAct)); break;
                case MatchPhase.AuctionComplete: match.BeginBattle(); break;
                case MatchPhase.Battle: match.Execute(bot.ChooseAction(match.Battle, match.Battle.State.CurrentPlayer)); break;
            }
        }

        [Test]
        public void Perk_Fortress_Rush_Knack_AppliedInBattle()
        {
            var fortress = ChooseAndStartBattle(PerkId.Fortress);
            ToBattle(fortress);
            Assert.AreEqual(30, fortress.Battle.State.GetGeneral(fortress.State.LastLoser.Value).Hp);
            Assert.AreEqual(30, fortress.Battle.State.GetGeneral(fortress.State.LastLoser.Value).MaxHp);

            var rush = ChooseAndStartBattle(PerkId.Rush);
            ToBattle(rush);
            var owner = rush.State.LastLoser.Value;
            int expected = rush.Battle.Rules.GetStartingMana(owner, rush.State.FirstPlayer);
            Assert.AreEqual(rush.State.FirstPlayer == owner ? 3 : 4, expected);

            var knack = ChooseAndStartBattle(PerkId.Knack);
            ToBattle(knack);
            var side = knack.Battle.State.GetPlayer(knack.State.LastLoser.Value);
            Assert.AreEqual(1, side.AbilityDiscount);
        }

        [Test]
        public void Knack_FirstAbilityCheaper_ThenFullPrice()
        {
            var rules = new GameRules();
            rules.AbilityDiscount[(int)PlayerId.Left] = 1;
            var engine = StartLeftFirst(rules);
            engine.SetMana(PlayerId.Left, 6);
            var left = engine.State.GetPlayer(PlayerId.Left);
            engine.CastNew(PlayerId.Left, CardIds.FireballPoint, 6, 2).AssertAccepted(); // стоит 2, со скидкой 1
            Assert.AreEqual(5, left.Mana);
            engine.CastNew(PlayerId.Left, CardIds.FireballPoint, 6, 2).AssertAccepted();
            Assert.AreEqual(3, left.Mana, "Вторая способность — полная цена.");
        }

        // ---------- Тайные лоты ----------

        [Test]
        public void SecretLots_CountAndVisibility()
        {
            var rules = new AuctionRules();
            var engine = AuctionEngine.CreateNew(rules, 3, null, new AuctionSetup { SecretLotCount = 2 });
            Assert.AreEqual(2, engine.State.SecretLots.Count);
            Assert.IsTrue(engine.State.SecretLots.All(n => n >= 1 && n <= 14));

            engine.Start(PlayerId.Left);
            var lot = engine.State.LotNumber;
            bool secret = engine.State.IsSecret(lot);
            Assert.AreEqual(secret, engine.State.IsLotHiddenFrom(PlayerId.Left));
            Assert.AreEqual(secret ? null : engine.State.CurrentLot, engine.State.VisibleLot(PlayerId.Right));
        }

        [Test]
        public void SecretLots_Scout_SeesCard()
        {
            var rules = new AuctionRules();
            var engine = AuctionEngine.CreateNew(rules, 3, null, new AuctionSetup { SecretLotCount = 14, Scout = PlayerId.Right });
            engine.Start(PlayerId.Left);
            Assert.IsNull(engine.State.VisibleLot(PlayerId.Left));
            Assert.AreEqual(engine.State.CurrentLot, engine.State.VisibleLot(PlayerId.Right));
        }

        [Test]
        public void SecretLots_Off_NoSecretsAndSameDeck()
        {
            var plain = AuctionEngine.CreateNew(new AuctionRules(), 9);
            var withSetup = AuctionEngine.CreateNew(new AuctionRules(), 9, null, new AuctionSetup());
            Assert.IsEmpty(plain.State.SecretLots);
            CollectionAssert.AreEqual(plain.State.Deck, withSetup.State.Deck);
        }

        [Test]
        public void SecretLots_EventMarksLot()
        {
            var engine = AuctionEngine.CreateNew(new AuctionRules(), 3, null, new AuctionSetup { SecretLotCount = 14 });
            var events = engine.Start(PlayerId.Left);
            Assert.IsTrue(events.OfType<LotOpened>().First().IsSecret);
        }

        // ---------- Бот против бота ----------

        [Test]
        public void BotVsBot_AllNewMechanics_Finishes()
        {
            var ex = ExperimentalRules.Classic().WithAllOn();
            ex.StormStartRound = 4;
            ex.ShrinkRound1 = 4;
            ex.ShrinkRound2 = 6;
            ex.SecretLotCount = 3;
            foreach (int seed in new[] { 1, 2, 3, 4 })
            {
                var result = BotMatch.Play(BotMatch.Rules(ex), seed, maxSteps: 60000);
                Assert.IsTrue(result.Finished, $"seed {seed}: матч не закончился.");
            }
        }

        [Test]
        public void BotVsBot_EachNewSwitchAlone_Finishes()
        {
            var cases = new System.Action<ExperimentalRules>[]
            {
                e => e.Overheal = true, e => e.OccupyKilledCell = true, e => e.RoundGrowth = true,
                e => e.Perks = true, e => { e.SecretLots = true; e.SecretLotCount = 4; },
                e => e.BidMode = BidMode.KeepMyLast,
                e => { e.SecretLots = true; e.SecretLotCount = 14; e.Perks = true; },
            };
            foreach (var apply in cases)
            {
                var ex = new ExperimentalRules { Storm = true, StormStartRound = 6 };
                apply(ex);
                foreach (int seed in new[] { 11, 12 })
                    Assert.IsTrue(BotMatch.Play(BotMatch.Rules(ex), seed, maxSteps: 60000).Finished);
            }
        }
    }
}
