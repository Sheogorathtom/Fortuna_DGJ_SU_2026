using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using Fortuna.Core.Auction;
using Fortuna.Core.Events;

namespace Fortuna.Core.Match
{
    // Лог партии (FIXES_v2 Решения §10). Чистые данные с публичными полями: Game сохраняет их в JSON.

    [Serializable]
    public sealed class LogEntry
    {
        public string Key;
        public string Value;
        public LogEntry() { }
        public LogEntry(string key, string value) { Key = key; Value = value; }
    }

    [Serializable]
    public sealed class LotLog
    {
        public int Lot;
        public string Card;
        public string Opener;
        /// <summary>«Left 5», «Right пас» — по порядку.</summary>
        public List<string> Bids = new List<string>();
        public string Winner;
        public int Price;
        public string Reason;
    }

    [Serializable]
    public sealed class AuctionLog
    {
        public double Seconds;
        public bool OverTarget;
        public List<LotLog> Lots = new List<LotLog>();
        public List<string> LeftCards = new List<string>();
        public List<string> RightCards = new List<string>();
        public int LeftCoinsBurned;
        public int RightCoinsBurned;
    }

    [Serializable]
    public sealed class DeathLog
    {
        public int Turn;
        public string Unit;
        public string Owner;
        public bool General;
        /// <summary>Чем убит: «атака minion (Left)», «контратака …», «карта fireball-point (Left)», «конец хода».</summary>
        public string Cause;
    }

    [Serializable]
    public sealed class BattleLog
    {
        public double Seconds;
        public bool OverTarget;
        public bool OverMax;
        /// <summary>Сколько ходов сыграно (ходы обеих сторон).</summary>
        public int Turns;
        /// <summary>«T3 Left fireball-point».</summary>
        public List<string> CardsPlayed = new List<string>();
        public int MagePlays;
        public int DamageToLeft;
        public int DamageToRight;
        public List<DeathLog> Deaths = new List<DeathLog>();
        /// <summary>Буря, сужения и прочие события конца боя.</summary>
        public List<string> Notes = new List<string>();
        public string Winner;
        public string EndReason;
        /// <summary>Чем нанесён последний удар по генералу.</summary>
        public string LastBlow;
    }

    [Serializable]
    public sealed class RoundLog
    {
        public int Round;
        public int Attempt;
        public string FirstPlayer;
        public List<string> Perks = new List<string>();
        public AuctionLog Auction = new AuctionLog();
        public BattleLog Battle = new BattleLog();
        public double Seconds;
        public string Winner;
    }

    [Serializable]
    public sealed class MatchLog
    {
        public string StartedAt;
        public int Seed;
        public string Profile;
        public List<LogEntry> Config = new List<LogEntry>();
        public double AuctionTargetSeconds;
        public double BattleTargetSeconds;
        public double BattleMaxSeconds;
        public List<RoundLog> Rounds = new List<RoundLog>();
        public double Seconds;
        public bool Finished;
        public string Winner;
        public int LeftWins;
        public int RightWins;
    }

    /// <summary>Цели по времени: в логе отметка, если вышли за них.</summary>
    public sealed class MatchLogTargets
    {
        public double AuctionSeconds = 180;
        public double BattleSeconds = 360;
        public double BattleMaxSeconds = 480;
    }

    /// <summary>
    /// Собирает лог из событий MatchEngine.Emitted. Время даёт вызывающий (секунды с начала матча),
    /// поэтому ядро не знает о часах Unity, а тесты передают что угодно.
    /// </summary>
    public sealed class MatchLogRecorder
    {
        private readonly Dictionary<UnitId, (string Def, PlayerId Owner)> _units = new Dictionary<UnitId, (string, PlayerId)>();
        private readonly MatchLogTargets _targets;
        private double _roundStart, _auctionStart, _battleStart;
        private bool _battleStarted;
        private int _turn;
        private LotLog _lot;

        public MatchLog Log { get; }

        private RoundLog Round => Log.Rounds.Count > 0 ? Log.Rounds[Log.Rounds.Count - 1] : null;

        public MatchLogRecorder(MatchRules rules, int seed, string profile, MatchLogTargets targets = null, string startedAt = null)
        {
            _targets = targets ?? new MatchLogTargets();
            Log = new MatchLog
            {
                StartedAt = startedAt ?? "",
                Seed = seed,
                Profile = profile ?? "",
                AuctionTargetSeconds = _targets.AuctionSeconds,
                BattleTargetSeconds = _targets.BattleSeconds,
                BattleMaxSeconds = _targets.BattleMaxSeconds,
                Config = DescribeConfig(rules),
            };
        }

        /// <summary>Пачка событий одной команды (или старта фазы) в момент now.</summary>
        public void Record(IReadOnlyList<IGameEvent> events, double now)
        {
            string cardCause = null;
            UnitId attacker = UnitId.None, defender = UnitId.None;

            foreach (var e in events)
            {
                switch (e)
                {
                    case PerkChosen perk:
                        _pendingNotes.Add($"Перк {perk.Perk} у {perk.Player}" + (perk.Perk == Fortuna.Core.Match.PerkId.Initiative ? $", первым {perk.FirstPlayer}" : ""));
                        break;
                    case RoundStarted s:
                        Log.Rounds.Add(new RoundLog { Round = s.RoundNumber, Attempt = s.Attempt, FirstPlayer = s.FirstPlayer.ToString() });
                        foreach (var note in _pendingNotes) Round.Battle.Notes.Add(note);
                        _pendingNotes.Clear();
                        _roundStart = _auctionStart = now;
                        _battleStarted = false;
                        _units.Clear();
                        _turn = 0;
                        break;

                    // ---------- Аукцион ----------
                    case LotOpened l:
                        _lot = new LotLog { Lot = l.LotNumber, Card = l.CardId + (l.IsSecret ? " [тайный]" : ""), Opener = l.Opener.ToString() };
                        Round?.Auction.Lots.Add(_lot);
                        break;
                    case BidPlaced b:
                        _lot?.Bids.Add($"{b.Player} {b.Amount}");
                        break;
                    case BidPassed p:
                        _lot?.Bids.Add($"{p.Player} пас");
                        break;
                    case LotAwarded a:
                        if (_lot != null)
                        {
                            _lot.Card = a.CardId;
                            _lot.Winner = a.Winner.ToString();
                            _lot.Price = a.Price;
                            _lot.Reason = a.Reason.ToString();
                        }
                        break;
                    case AuctionEnded end when Round != null:
                        Round.Auction.LeftCards = end.LeftCards.ToList();
                        Round.Auction.RightCards = end.RightCards.ToList();
                        Round.Auction.LeftCoinsBurned = end.LeftCoinsBurned;
                        Round.Auction.RightCoinsBurned = end.RightCoinsBurned;
                        break;
                    case AuctionPhaseCompleted _ when Round != null:
                        Round.Auction.Seconds = now - _auctionStart;
                        Round.Auction.OverTarget = _targets.AuctionSeconds > 0 && Round.Auction.Seconds > _targets.AuctionSeconds;
                        break;

                    // ---------- Бой ----------
                    case UnitSpawned u:
                        StartBattleOnce(now);
                        _units[u.UnitId] = (u.DefinitionId, u.Owner);
                        break;
                    case TurnStarted t:
                        StartBattleOnce(now);
                        _turn = t.TurnNumber;
                        if (Round != null) Round.Battle.Turns = Math.Max(Round.Battle.Turns, t.TurnNumber);
                        break;
                    case CardPlayed c when Round != null:
                        Round.Battle.CardsPlayed.Add($"T{_turn} {c.Player} {c.DefinitionId}");
                        if (c.DefinitionId == Cards.CardIds.Mage) Round.Battle.MagePlays++;
                        cardCause = $"карта {c.DefinitionId} ({c.Player})";
                        break;
                    case UnitAttacked a:
                        attacker = a.AttackerId;
                        defender = a.TargetId;
                        break;
                    case UnitDamaged d when Round != null:
                        if (_units.TryGetValue(d.UnitId, out var hurt))
                        {
                            if (hurt.Owner == PlayerId.Left) Round.Battle.DamageToLeft += d.Amount;
                            else Round.Battle.DamageToRight += d.Amount;
                        }
                        break;
                    case UnitDied died when Round != null:
                    {
                        var cause = Cause(died.UnitId, cardCause, attacker, defender, events);
                        var name = _units.TryGetValue(died.UnitId, out var info) ? info.Def : died.UnitId.ToString();
                        Round.Battle.Deaths.Add(new DeathLog { Turn = _turn, Unit = name, Owner = died.Owner.ToString(), General = died.WasGeneral, Cause = cause });
                        if (died.WasGeneral) Round.Battle.LastBlow = cause;
                        break;
                    }
                    case GameOver over when Round != null:
                        Round.Battle.Winner = over.Winner?.ToString() ?? "ничья";
                        Round.Battle.EndReason = over.Reason.ToString();
                        break;

                    // ---------- Матч ----------
                    case RoundEnded r when Round != null:
                        Round.Battle.Seconds = _battleStarted ? now - _battleStart : 0;
                        Round.Battle.OverTarget = _targets.BattleSeconds > 0 && Round.Battle.Seconds > _targets.BattleSeconds;
                        Round.Battle.OverMax = _targets.BattleMaxSeconds > 0 && Round.Battle.Seconds > _targets.BattleMaxSeconds;
                        Round.Seconds = now - _roundStart;
                        Round.Winner = r.Winner?.ToString() ?? "ничья";
                        Log.LeftWins = r.LeftWins;
                        Log.RightWins = r.RightWins;
                        break;
                    case MatchOver m:
                        Log.Finished = true;
                        Log.Winner = m.Winner.ToString();
                        Log.LeftWins = m.LeftWins;
                        Log.RightWins = m.RightWins;
                        Log.Seconds = now;
                        break;
                }
            }
            if (!Log.Finished) Log.Seconds = now;
        }

        /// <summary>Записать заметку в бой текущего раунда (Буря, сужение…).</summary>
        private readonly List<string> _pendingNotes = new List<string>();

        public void Note(string text)
        {
            Round?.Battle.Notes.Add($"T{_turn} {text}");
        }

        private void StartBattleOnce(double now)
        {
            if (_battleStarted) return;
            _battleStarted = true;
            _battleStart = now;
        }

        private string Cause(UnitId dead, string cardCause, UnitId attacker, UnitId defender, IReadOnlyList<IGameEvent> events)
        {
            if (cardCause != null) return cardCause;
            var hit = events.OfType<UnitDamaged>().LastOrDefault(d => d.UnitId == dead);
            if (hit != null && !hit.SourceId.IsNone)
            {
                var source = _units.TryGetValue(hit.SourceId, out var s) ? $"{s.Def} ({s.Owner})" : hit.SourceId.ToString();
                if (hit.SourceId == attacker) return $"атака {source}";
                if (hit.SourceId == defender) return $"контратака {source}";
                return source;
            }
            return "конец хода";
        }

        /// <summary>Какие переключатели и числа стояли.</summary>
        public static List<LogEntry> DescribeConfig(MatchRules rules)
        {
            var list = new List<LogEntry>
            {
                new LogEntry("WinsNeeded", rules.WinsNeeded.ToString()),
                new LogEntry("AuctionMode", rules.Auction.Mode.ToString()),
                new LogEntry("StartingCoins", rules.Auction.StartingCoins.ToString()),
                new LogEntry("CardsPerPlayer", rules.Auction.CardsPerPlayer.ToString()),
                new LogEntry("Mana", $"{rules.Battle.FirstPlayerStartingMana}/{rules.Battle.SecondPlayerStartingMana} max {rules.Battle.MaxMana}"),
                new LogEntry("GeneralHp", rules.Battle.GeneralStats.MaxHp.ToString()),
                new LogEntry("GeneralMove", rules.Battle.GeneralStats.MoveRange.ToString()),
                new LogEntry("HandSize", rules.Battle.HandSize.ToString()),
                new LogEntry("TurnLimit", rules.Battle.TurnLimit.ToString()),
            };
            foreach (var field in typeof(ExperimentalRules).GetFields(BindingFlags.Public | BindingFlags.Instance))
                list.Add(new LogEntry("FIXES." + field.Name, Convert.ToString(field.GetValue(rules.Experimental), CultureInfo.InvariantCulture)));
            return list;
        }

        /// <summary>Короткая сводка для чтения глазами.</summary>
        public static string Summary(MatchLog log)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Матч {log.StartedAt}  seed {log.Seed}  профиль {log.Profile}");
            sb.AppendLine(log.Finished
                ? $"Победитель: {log.Winner}  ({log.LeftWins}:{log.RightWins}), всего {Time(log.Seconds)}"
                : $"Не доигран ({log.LeftWins}:{log.RightWins}), прошло {Time(log.Seconds)}");
            var on = log.Config.Where(c => c.Key.StartsWith("FIXES.") && c.Value == "True").Select(c => c.Key.Substring(6)).ToList();
            sb.AppendLine("Включено: " + (on.Count > 0 ? string.Join(", ", on) : "ничего (Classic)"));
            foreach (var r in log.Rounds)
            {
                sb.AppendLine();
                sb.AppendLine($"Раунд {r.Round}{(r.Attempt > 1 ? $" (переигровка {r.Attempt - 1})" : "")}: первый {r.FirstPlayer}, победитель {r.Winner ?? "—"}, {Time(r.Seconds)}");
                if (r.Perks.Count > 0) sb.AppendLine("  Перки: " + string.Join(", ", r.Perks));
                sb.AppendLine($"  Аукцион {Time(r.Auction.Seconds)}{(r.Auction.OverTarget ? " (дольше цели!)" : "")}: Left {string.Join(", ", r.Auction.LeftCards)} | Right {string.Join(", ", r.Auction.RightCards)}");
                var b = r.Battle;
                sb.AppendLine($"  Бой {Time(b.Seconds)}{(b.OverMax ? " (дольше максимума!)" : b.OverTarget ? " (дольше цели!)" : "")}: ходов {b.Turns}, карт {b.CardsPlayed.Count}, маг {b.MagePlays}, урон Left {b.DamageToLeft} / Right {b.DamageToRight}, погибло {b.Deaths.Count}");
                foreach (var note in b.Notes) sb.AppendLine("    " + note);
                sb.AppendLine($"  Итог: {b.Winner ?? "—"} ({b.EndReason}), последний удар: {b.LastBlow ?? "—"}");
            }
            return sb.ToString();
        }

        private static string Time(double seconds) =>
            seconds <= 0 ? "0:00" : $"{(int)(seconds / 60)}:{(int)(seconds % 60):00}";
    }
}
