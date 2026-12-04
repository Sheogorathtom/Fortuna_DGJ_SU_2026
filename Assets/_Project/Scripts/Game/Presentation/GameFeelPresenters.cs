using System.Collections;
using System.Collections.Generic;
using Fortuna.Core.Events;
using Fortuna.Game.Config;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.Presentation
{
    /// <summary>Простые тона из кода (FIXES_v2 §7.5). Громкость и выключение — в VisualConfig.</summary>
    public static class FeelAudio
    {
        private static readonly Dictionary<int, AudioClip> Cache = new Dictionary<int, AudioClip>();

        public static AudioClip Tone(float frequency, float seconds = 0.12f, float decay = 6f)
        {
            int key = Mathf.RoundToInt(frequency * 10f) * 1000 + Mathf.RoundToInt(seconds * 100f);
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            const int rate = 22050;
            int samples = Mathf.Max(1, (int)(rate * seconds));
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * Mathf.Exp(-decay * t / seconds) * 0.6f;
            }
            var clip = AudioClip.Create($"tone{frequency}", samples, 1, rate, false);
            clip.SetData(data, 0);
            Cache[key] = clip;
            return clip;
        }
    }

    /// <summary>Ощущение удара: пауза и тряска на убийстве, счётчик серии, красные края и сердцебиение у генерала при Буре.</summary>
    public sealed class GameFeelPresenters : IPresenterModule
    {
        private sealed class Runner : MonoBehaviour { }

        private readonly PresentationContext _ctx;
        private readonly HashSet<Fortuna.Core.UnitId> _generals = new HashSet<Fortuna.Core.UnitId>();
        private readonly Dictionary<Fortuna.Core.UnitId, int> _generalHp = new Dictionary<Fortuna.Core.UnitId, int>();
        private Runner _runner;
        private AudioSource _audio;
        private Image[] _edges;
        private bool _storm;
        private bool _over;
        private bool _danger;
        private float _lastKillTime = -10f;
        private int _streak;

        public GameFeelPresenters(PresentationContext context) => _ctx = context;

        private VisualConfig Config => _ctx.Config;

        public void Install(EventPlayer player)
        {
            var go = new GameObject("GameFeel");
            go.transform.SetParent(_ctx.UnitsRoot, false);
            _runner = go.AddComponent<Runner>();
            _audio = go.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            BuildEdges();

            player.On<UnitSpawned>(e =>
            {
                if (e.DefinitionId != _ctx.Rules.GeneralStats.DefinitionId) return;
                _generals.Add(e.UnitId);
                _generalHp[e.UnitId] = e.Hp;
            });
            player.On<UnitDamaged>(OnDamaged);
            player.On<UnitHealed>(e => { if (_generals.Contains(e.UnitId)) { _generalHp[e.UnitId] = e.HpAfter; UpdateDanger(); } });
            player.On<UnitDied>(OnDied);
            player.On<StormHit>(e => { _storm = true; UpdateDanger(); });
            player.On<GameOver>(e => { _over = true; UpdateDanger(); });
        }

        private IEnumerator OnDamaged(UnitDamaged e)
        {
            if (_generals.Contains(e.UnitId)) { _generalHp[e.UnitId] = e.HpAfter; UpdateDanger(); }
            Play(200f + Mathf.Min(e.Amount, 8) * 40f, 0.1f);
            yield break;
        }

        private IEnumerator OnDied(UnitDied e)
        {
            if (_generals.Contains(e.UnitId)) { _generalHp[e.UnitId] = 0; UpdateDanger(); }
            float now = Time.unscaledTime;
            _streak = now - _lastKillTime < 1.2f ? _streak + 1 : 1;
            _lastKillTime = now;

            Play(120f, 0.18f, 5f);
            _runner.StartCoroutine(Shake(0.18f, 0.12f));
            if (_streak >= 2)
            {
                Play(260f * Mathf.Pow(1.26f, _streak), 0.2f);
                var view = _ctx.FindUnit(e.UnitId);
                var at = view != null ? view.transform.position : Vector3.zero;
                Util.FloatingText.Spawn($"×{_streak}", new Color(1f, 0.85f, 0.2f), at + Vector3.up * 2.2f, Config.StreakSeconds, 3f);
            }
            yield return new WaitForSecondsRealtime(Config.KillPauseSeconds); // пауза на убийстве
        }

        private IEnumerator Shake(float seconds, float amplitude)
        {
            var cam = Camera.main;
            if (cam == null) yield break;
            var tr = cam.transform;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = 1f - t / seconds;
                var offset = Random.insideUnitSphere * amplitude * k;
                tr.position += offset;
                yield return null;
                if (tr == null) yield break;
                tr.position -= offset;
            }
        }

        // ---------- Красные края и сердцебиение ----------

        private void UpdateDanger()
        {
            bool low = false;
            foreach (var hp in _generalHp.Values)
                if (hp > 0 && hp <= Config.GameFeelLowHp) low = true;
            bool danger = _storm && low && !_over;
            if (danger == _danger) return;
            _danger = danger;
            if (danger) _runner.StartCoroutine(Heartbeat());
            else SetEdges(0f);
        }

        private IEnumerator Heartbeat()
        {
            while (_danger && _runner != null)
            {
                Play(70f, 0.12f, 4f);
                SetEdges(0.45f);
                yield return new WaitForSecondsRealtime(0.15f);
                Play(60f, 0.1f, 4f);
                SetEdges(0.2f);
                yield return new WaitForSecondsRealtime(0.75f);
            }
            SetEdges(0f);
        }

        private void BuildEdges()
        {
            var parent = _ctx.Hud.transform;
            _edges = new Image[4];
            var anchors = new[]
            {
                (new Vector2(0, 0), new Vector2(1, 0.08f)), (new Vector2(0, 0.92f), new Vector2(1, 1)),
                (new Vector2(0, 0), new Vector2(0.05f, 1)), (new Vector2(0.95f, 0), new Vector2(1, 1)),
            };
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("DangerEdge", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = anchors[i].Item1;
                rect.anchorMax = anchors[i].Item2;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                _edges[i] = go.GetComponent<Image>();
                _edges[i].raycastTarget = false;
                _edges[i].color = new Color(0.9f, 0.05f, 0.05f, 0f);
            }
        }

        private void SetEdges(float alpha)
        {
            if (_edges == null) return;
            foreach (var edge in _edges)
                if (edge != null) edge.color = new Color(0.9f, 0.05f, 0.05f, alpha);
        }

        private void Play(float frequency, float seconds, float decay = 6f)
        {
            if (Config.GameFeelMute || _audio == null) return;
            _audio.PlayOneShot(FeelAudio.Tone(frequency, seconds, decay), Mathf.Clamp01(Config.GameFeelVolume));
        }
    }
}
