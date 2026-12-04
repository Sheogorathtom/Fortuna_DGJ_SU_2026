using System.Collections.Generic;
using System.Linq;
using Fortuna.AI;
using Fortuna.Core.Cards;
using Fortuna.Core.Events;
using Fortuna.Core.Match;

namespace Fortuna.Core.Tests
{
    /// <summary>Полный матч бот против бота на заданных правилах — основа проверок «любая комбинация переключателей не ломает игру».</summary>
    internal static class BotMatch
    {
        public sealed class Result
        {
            public MatchEngine Match;
            public List<string> Events = new List<string>();
            public int Steps;
            public bool Finished;
        }

        /// <summary>Тип и все публичные свойства события: сравнение двух прогонов по существу, а не по ToString().</summary>
        public static string Dump(IGameEvent e)
        {
            var parts = e.GetType().GetProperties().Select(p =>
            {
                var value = p.GetValue(e);
                var text = value is System.Collections.IEnumerable list && !(value is string)
                    ? string.Join(",", list.Cast<object>())
                    : value?.ToString();
                return $"{p.Name}={text}";
            });
            return e.GetType().Name + " " + string.Join(" ", parts);
        }

        public static MatchRules Rules(ExperimentalRules experimental = null, GameRules battle = null)
        {
            var battleRules = battle ?? new GameRules();
            return new MatchRules { Battle = battleRules, Experimental = experimental ?? ExperimentalRules.Classic() };
        }

        public static Result Play(MatchRules rules, int seed, int maxSteps = 20000, MatchLogRecorder recorder = null, double secondsPerStep = 1.0, System.Func<MatchEngine, bool> stopWhen = null)
        {
            var result = new Result();
            var bidder = new ValueAuctionBidder(rules.Battle.Cards);
            var bot = new GreedyBot(new BotWeights());
            var match = new MatchEngine(rules, seed);
            result.Match = match;
            double clock = 0;
            match.Emitted += events =>
            {
                result.Events.AddRange(events.Select(Dump));
                recorder?.Record(events, clock);
            };

            match.Start();
            while (result.Steps < maxSteps && match.State.Phase != MatchPhase.Over)
            {
                if (stopWhen != null && stopWhen(match)) break;
                result.Steps++;
                clock += secondsPerStep;
                switch (match.State.Phase)
                {
                    case MatchPhase.Auction:
                        if (!match.Execute(bidder.ChooseAction(match.Auction, match.Auction.State.ToAct)).IsAccepted)
                            throw new System.InvalidOperationException("Бот аукциона выбрал недопустимую команду.");
                        break;
                    case MatchPhase.AuctionComplete:
                        match.BeginBattle();
                        break;
                    case MatchPhase.Battle:
                        if (!match.Execute(bot.ChooseAction(match.Battle, match.Battle.State.CurrentPlayer)).IsAccepted)
                            throw new System.InvalidOperationException("Бот боя выбрал недопустимую команду.");
                        break;
                    case MatchPhase.RoundComplete:
                        match.NextRound();
                        break;
                    case MatchPhase.PerkChoice:
                        var perk = Fortuna.AI.PerkChooser.Choose(match.State.PerkOptions);
                        var first = perk == Fortuna.Core.Match.PerkId.Initiative ? Fortuna.AI.PerkChooser.FirstFor(match.State.LastLoser.Value) : (PlayerId?)null;
                        if (match.ChoosePerk(perk, first) == null) throw new System.InvalidOperationException("Выбор перка отклонён.");
                        break;
                }
            }
            result.Finished = match.State.Phase == MatchPhase.Over;
            return result;
        }
    }
}
