using System.Linq;
using Fortuna.Core.Match;
using NUnit.Framework;

namespace Fortuna.Core.Tests
{
    /// <summary>FIXES_v2 §10: лог катки собирается из событий и отвечает на вопросы про темп и баланс.</summary>
    public class MatchLogTests
    {
        private static (BotMatch.Result result, MatchLog log) PlayLogged(int seed, MatchLogTargets targets = null, ExperimentalRules ex = null)
        {
            var rules = BotMatch.Rules(ex);
            // Рекордер нужен до первого события, поэтому создаём заранее по seed матча.
            var recorder = new MatchLogRecorder(rules, seed, "Test", targets, "2026-01-01 00:00:00");
            var result = BotMatch.Play(rules, seed, recorder: recorder);
            return (result, recorder.Log);
        }

        [Test]
        public void Log_HasRounds_Auction_Battle_AndWinner()
        {
            var (result, log) = PlayLogged(5);

            Assert.IsTrue(log.Finished);
            Assert.AreEqual(result.Match.State.Winner.ToString(), log.Winner);
            Assert.AreEqual(result.Match.State.WinsOf(PlayerId.Left), log.LeftWins);
            Assert.GreaterOrEqual(log.Rounds.Count, 2);

            var round = log.Rounds[0];
            Assert.AreEqual(1, round.Round);
            Assert.AreEqual(14, round.Auction.Lots.Count, "Аукцион: 14 лотов.");
            Assert.IsTrue(round.Auction.Lots.All(l => l.Winner != null && l.Bids != null));
            Assert.AreEqual(7, round.Auction.LeftCards.Count);
            Assert.AreEqual(7, round.Auction.RightCards.Count);
            Assert.Greater(round.Battle.Turns, 0);
            Assert.IsNotNull(round.Battle.Winner);
            Assert.IsNotNull(round.Battle.EndReason);
        }

        [Test]
        public void Log_RecordsBattleDeaths_WithCause_AndLastBlow()
        {
            var (_, log) = PlayLogged(5);

            var round = log.Rounds.First(r => r.Battle.Winner != "ничья");
            var generalDeaths = round.Battle.Deaths.Where(d => d.General).ToList();
            Assert.IsNotEmpty(generalDeaths, "Победа по смерти генерала записана.");
            Assert.IsFalse(string.IsNullOrEmpty(round.Battle.LastBlow));
            Assert.IsTrue(round.Battle.Deaths.All(d => !string.IsNullOrEmpty(d.Cause) && d.Turn >= 1));
        }

        [Test]
        public void Log_CountsCardsAndMagePlays()
        {
            var (_, log) = PlayLogged(5);
            var battles = log.Rounds.Select(r => r.Battle).ToList();

            Assert.IsTrue(battles.Any(b => b.CardsPlayed.Count > 0));
            foreach (var b in battles)
                Assert.AreEqual(b.CardsPlayed.Count(c => c.EndsWith(" mage")), b.MagePlays);
        }

        [Test]
        public void Log_TracksDamageBySide()
        {
            var (_, log) = PlayLogged(5);
            Assert.Greater(log.Rounds.Sum(r => r.Battle.DamageToLeft + r.Battle.DamageToRight), 0);
        }

        [Test]
        public void Log_Timers_FlagOverTarget()
        {
            // 1 секунда на шаг бота; крошечные цели — всё «дольше цели».
            var targets = new MatchLogTargets { AuctionSeconds = 1, BattleSeconds = 1, BattleMaxSeconds = 2 };
            var (_, tight) = PlayLogged(5, targets);
            Assert.IsTrue(tight.Rounds.All(r => r.Auction.OverTarget && r.Battle.OverTarget && r.Battle.OverMax));

            var generous = new MatchLogTargets { AuctionSeconds = 1e9, BattleSeconds = 1e9, BattleMaxSeconds = 1e9 };
            var (_, loose) = PlayLogged(5, generous);
            Assert.IsTrue(loose.Rounds.All(r => !r.Auction.OverTarget && !r.Battle.OverTarget && !r.Battle.OverMax));
            Assert.Greater(loose.Seconds, 0);
            Assert.Greater(loose.Rounds[0].Seconds, 0);
            Assert.Greater(loose.Rounds[0].Auction.Seconds, 0);
        }

        [Test]
        public void Log_ConfigListsSwitchesAndNumbers()
        {
            var ex = new ExperimentalRules { Storm = true, StormStartRound = 10 };
            var (_, log) = PlayLogged(5, ex: ex);

            string Value(string key) => log.Config.Single(c => c.Key == key).Value;
            Assert.AreEqual("True", Value("FIXES.Storm"));
            Assert.AreEqual("10", Value("FIXES.StormStartRound"));
            Assert.AreEqual("False", Value("FIXES.Shrink"));
            Assert.AreEqual("25", Value("GeneralHp"));
        }

        [Test]
        public void Summary_ContainsKeyFacts()
        {
            var (_, log) = PlayLogged(5);
            var text = MatchLogRecorder.Summary(log);

            StringAssert.Contains("Победитель", text);
            StringAssert.Contains("Раунд 1", text);
            StringAssert.Contains("Аукцион", text);
            StringAssert.Contains("Бой", text);
            StringAssert.Contains("ничего (Classic)", text);
        }

        [Test]
        public void Note_GoesIntoCurrentBattle()
        {
            var rules = BotMatch.Rules();
            var recorder = new MatchLogRecorder(rules, 1, "Test");
            var result = BotMatch.Play(rules, 1, maxSteps: 40, recorder: recorder);
            recorder.Note("Буря: 1");
            Assert.IsTrue(recorder.Log.Rounds.Last().Battle.Notes.Any(n => n.EndsWith("Буря: 1")));
        }

        [Test]
        public void EmittedEvents_CoverWholeMatch_InOrder()
        {
            var result = BotMatch.Play(BotMatch.Rules(), 7);
            Assert.IsTrue(result.Events[0].StartsWith("MatchStarted"));
            Assert.IsTrue(result.Events.Last().StartsWith("MatchOver"));
        }
    }
}
