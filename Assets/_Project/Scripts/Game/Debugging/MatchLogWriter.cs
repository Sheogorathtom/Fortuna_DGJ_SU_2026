using System;
using System.Collections.Generic;
using System.IO;
using Fortuna.Core.Events;
using Fortuna.Core.Match;
using Fortuna.Game.Data;
using UnityEngine;

namespace Fortuna.Game.Debugging
{
    /// <summary>
    /// Пишет лог катки (FIXES_v2 §10) в MatchLogs/: JSON со всем и текстовую сводку.
    /// Подписывается на MatchEngine.Emitted ДО Start(), чтобы не потерять первые события.
    /// Файл перезаписывается после каждого раунда и в конце матча, поэтому недоигранная партия тоже остаётся.
    /// </summary>
    public sealed class MatchLogWriter
    {
        private readonly MatchLogRecorder _recorder;
        private readonly string _basePath;
        private readonly float _startTime;
        private readonly Func<float> _clock;

        public MatchLog Log => _recorder.Log;
        public string JsonPath => _basePath + ".json";
        public string SummaryPath => _basePath + ".txt";

        /// <summary>Папка логов: в редакторе — MatchLogs/ рядом с Assets, в сборке — persistentDataPath.</summary>
        public static string Folder =>
            Application.isEditor
                ? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "MatchLogs")
                : Path.Combine(Application.persistentDataPath, "MatchLogs");

        public MatchLogWriter(MatchEngine match, MatchConfig config, Func<float> clock = null)
        {
            _clock = clock ?? (() => Time.realtimeSinceStartup);
            _startTime = _clock();
            var targets = new MatchLogTargets
            {
                AuctionSeconds = (config != null ? config.AuctionTargetMinutes : 3f) * 60.0,
                BattleSeconds = (config != null ? config.BattleTargetMinutes : 6f) * 60.0,
                BattleMaxSeconds = (config != null ? config.BattleMaxMinutes : 8f) * 60.0,
            };
            var profile = config != null ? config.Profile.ToString() : "Classic";
            _recorder = new MatchLogRecorder(match.Rules, match.State.Seed, profile, targets, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            _basePath = Path.Combine(Folder, $"match-{DateTime.Now:yyyyMMdd-HHmmss}-{match.State.Seed}");
            match.Emitted += OnEmitted;
        }

        private void OnEmitted(IReadOnlyList<IGameEvent> events)
        {
            _recorder.Record(events, _clock() - _startTime);
            foreach (var e in events)
                if (e is RoundEnded || e is MatchOver) { Flush(); break; }
        }

        /// <summary>Записать файлы (вызывается и при выходе, чтобы сохранить недоигранную партию).</summary>
        public void Flush()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(JsonPath, JsonUtility.ToJson(Log, prettyPrint: true));
                File.WriteAllText(SummaryPath, MatchLogRecorder.Summary(Log));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"MatchLogWriter: could not write the log: {e.Message}");
            }
        }
    }
}
