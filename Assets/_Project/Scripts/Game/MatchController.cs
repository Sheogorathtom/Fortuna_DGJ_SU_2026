using System.Collections;
using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Core.Events;
using Fortuna.Core.Match;
using Fortuna.Game.Auction;
using Fortuna.Game.Board;
using Fortuna.Game.Bot;
using Fortuna.Game.Config;
using Fortuna.Game.Data;
using Fortuna.Game.Debugging;
using Fortuna.Game.Input;
using Fortuna.Game.Presentation;
using Fortuna.Game.UI;
using Fortuna.Game.Util;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Fortuna.Game
{
    /// <summary>
    /// Матч на одной сцене (GDD §1, §5): раунд = аукцион → бой, до двух побед.
    /// Аукцион и бой — отдельные корни (AuctionController / BattleController) на общем столе. Переход плавный:
    /// всё аукционное «уезжает» по столу, доска выкатывается, камера переходит к углу боя; ввод в это время заблокирован.
    /// После боя — экран итога раунда, сцена ничьей (переигровка с новым аукционом) или конец матча.
    /// Правил здесь нет: только порядок фаз, который задаёт MatchEngine.
    /// </summary>
    public sealed class MatchController : MonoBehaviour
    {
        [SerializeField] private VisualConfig _visualConfig;
        [SerializeField] private MatchConfig _config;
        [Tooltip("Камера с AuctionCameraRig и BoardCameraRig: ракурс аукциона и ракурс боя.")]
        [SerializeField] private Camera _camera;
        [Tooltip("0 — случайный матч; любое другое число повторяет его.")]
        [SerializeField] private int _seed;
        [SerializeField] private PlayerId _humanSide = PlayerId.Left;

        [Header("Переход")]
        [Min(0.1f)] [SerializeField] private float _slideSeconds = 1.1f;
        [Tooltip("Проявление HUD после въезда стола/доски (сек).")]
        [Min(0.01f)] [SerializeField] private float _hudFadeSeconds = 0.35f;
        [Tooltip("На сколько уезжают аукцион и доска (единицы мира).")]
        [SerializeField] private float _slideDistance = 24f;
        [TextArea] [SerializeField] private string _battleHelp = "ЛКМ — выбрать / действие\nПКМ, Esc — отмена\nQ — повернуть область";

        private MatchEngine _match;
        private AuctionCameraRig _auctionRig;
        private BoardCameraRig _boardRig;
        private AuctionController _auction;
        private BattleController _battle;
        private RoundResultPanel _result;
        private Transform _table;
        private LifeTokens _lives;
        private int _livesLost;
        private SoundPlayer _sound;

        public MatchEngine Match => _match;
        public AuctionController Auction => _auction;
        public BattleController Battle => _battle;

        /// <summary>Идёт переход между фазами.</summary>
        public bool InTransition { get; private set; }

        private MatchLogWriter _logWriter;

        private void OnDestroy() => _logWriter?.Flush();

        private void Start()
        {
            if (_visualConfig == null || _camera == null)
            {
                Debug.LogError("MatchController: VisualConfig and Camera are required.", this);
                enabled = false;
                return;
            }
            _auctionRig = _camera.GetComponent<AuctionCameraRig>();
            _boardRig = _camera.GetComponent<BoardCameraRig>();
            EnsureEventSystem();
            BuildTable();
            _result = RoundResultPanel.Create(CreateOverlay().transform, _visualConfig);

            var rules = _config != null ? _config.ToMatchRules() : new MatchRules();
            _match = new MatchEngine(rules, _seed == 0 ? (int?)null : _seed);
            _lives = new LifeTokens(_table, _visualConfig, rules.WinsNeeded);
            _sound = new SoundPlayer(_visualConfig.Sounds, transform);
            _sound.StartMusic();
            if (_config != null && _config.LogEnabled) _logWriter = new MatchLogWriter(_match, _config); // до Start(): первые события тоже в лог
            StartCoroutine(ShowAuction(_match.Start(), slideIn: false));
        }

        // ---------- Фазы ----------

        private IEnumerator ShowAuction(IReadOnlyList<IGameEvent> events, bool slideIn)
        {
            InTransition = true;
            var go = new GameObject($"Auction · round {_match.State.RoundNumber}.{_match.State.Attempt}");
            go.transform.SetParent(transform, false);
            go.AddComponent<EventPlayer>();
            _auction = go.AddComponent<AuctionController>();
            _auction.Configure(_visualConfig, _config, null);
            go.AddComponent<AuctionInputController>();
            go.AddComponent<AuctionBotController>();
            _auction.Locked = true;
            _auction.Completed += () => StartCoroutine(AuctionToBattle());
            _auction.Begin(_match, new IGameEvent[0]);

            var from = CameraPose();
            if (_boardRig != null) _boardRig.enabled = false;
            if (_auctionRig != null) { _auctionRig.enabled = true; _auctionRig.Fit(); }
            var to = CameraPose();

            CanvasGroup hud = null;
            if (slideIn)
            {
                // HUD скрыт, пока стол едет: его заполняют события раунда, они пойдут после въезда.
                SetCamera(from);
                go.transform.position = Vector3.right * _slideDistance;
                hud = Group(_auction.Hud.gameObject);
                hud.alpha = 0f;
                yield return Together(
                    Slide(go.transform, Vector3.zero),
                    MoveCamera(from, to));
            }

            _auction.Locked = false;
            InTransition = false;
            _auction.Events.Enqueue(events);
            if (hud != null) yield return Fade(hud, 1f, _hudFadeSeconds);
        }

        private IEnumerator AuctionToBattle()
        {
            InTransition = true;
            _auction.Locked = true;
            var startEvents = _match.BeginBattle();
            var from = CameraPose();

            var go = new GameObject($"Battle · round {_match.State.RoundNumber}.{_match.State.Attempt}");
            go.transform.SetParent(transform, false);
            go.AddComponent<EventPlayer>();
            _battle = go.AddComponent<BattleController>();
            _battle.Configure(_visualConfig, _config, _boardRig, _battleHelp);
            go.AddComponent<PlayerInputController>();
            go.AddComponent<BotController>();
            _battle.Locked = true;
            if (_auctionRig != null) _auctionRig.enabled = false;
            if (_boardRig != null) _boardRig.enabled = true;
            _battle.Begin(_match, new IGameEvent[0]);          // строит доску в центре и ставит камеру боя
            _battle.Events.On<RoundEnded>(e => StartCoroutine(ShowRoundResult(e)));
            var to = CameraPose();

            // Доска ждёт за краем стола, HUD боя скрыт.
            SetCamera(from);
            go.transform.position = Vector3.left * _slideDistance;
            var battleHud = Group(_battle.Presentation.Hud.gameObject);
            battleHud.alpha = 0f;

            // 1) Аукцион уезжает по столу.
            var auctionGo = _auction.gameObject;
            yield return Together(
                Slide(auctionGo.transform, Vector3.right * _slideDistance),
                Fade(Group(_auction.Hud.gameObject), 0f));
            Destroy(auctionGo);
            _auction = null;

            // 2) Доска выкатывается и встаёт на место, камера переходит к ракурсу боя.
            yield return Together(
                Slide(go.transform, Vector3.zero),
                MoveCamera(from, to));

            // 3) События старта боя заполняют HUD — он проявляется уже с картами и маной.
            _battle.Locked = false;
            InTransition = false;
            _battle.Events.Enqueue(startEvents);
            yield return Fade(battleHud, 1f, _hudFadeSeconds);
        }

        private IEnumerator ShowRoundResult(RoundEnded e)
        {
            _battle.Locked = true;
            yield return new WaitUntil(() => !_battle.Events.IsBusy);
            yield return new WaitForSecondsRealtime(_visualConfig.RoundResultDelay);

            var sounds = _visualConfig.Sounds;
            if (e.Winner.HasValue && e.Winner.Value != _humanSide) // ничья жизни не отнимает
            {
                _livesLost++;
                _lives?.SetLost(_livesLost);
                if (sounds != null) _sound?.Play(sounds.IncubatorBreak);
            }

            var state = _match.State;
            if (sounds != null && _sound != null && e.Winner.HasValue) // ничья — без звука победы/поражения
            {
                bool humanWon = e.Winner.Value == _humanSide;
                bool matchOver = state.Phase == MatchPhase.Over;
                _sound.Play(matchOver
                    ? (humanWon ? sounds.MatchWin : sounds.MatchLose)
                    : (humanWon ? sounds.RoundWin : sounds.RoundLose));
            }
            string score = $"Счёт  {state.WinsOf(_humanSide)} : {state.WinsOf(_humanSide.Opponent())}";
            string limit = TurnLimitText(e);
            if (state.Phase == MatchPhase.Over)
            {
                bool won = state.Winner == _humanSide;
                _result.Show(won ? "Победа в матче!" : "Поражение в матче", _visualConfig.SideColor(state.Winner.Value), score,
                    limit + (won ? "Демон повержен. Удача на вашей стороне." : $"{_visualConfig.SideName(state.Winner.Value)} первым набрал {_match.Rules.WinsNeeded} победы."),
                    "Новый матч", () => SceneManager.LoadScene(gameObject.scene.buildIndex));
            }
            else if (e.IsDraw)
            {
                _result.Show("Ничья", _visualConfig.PaperInkColor, score,
                    (limit.Length > 0 ? limit : "Оба генерала пали одновременно.\n") + $"Раунд {state.RoundNumber} переигрывается: новый аукцион, первым снова {FirstName(state.FirstPlayer)}.",
                    "Новый аукцион", () => StartCoroutine(BattleToAuction()));
            }
            else
            {
                bool won = e.Winner == _humanSide;
                _result.Show(won ? $"Раунд {e.RoundNumber}: победа" : $"Раунд {e.RoundNumber}: поражение", _visualConfig.SideColor(e.Winner.Value), score,
                    limit + $"Раунд {state.RoundNumber}: {(_match.Rules.Experimental.Perks ? "проигравший раунд выбирает перк, он может решить, кто первый." : "первым торгуется и ходит " + FirstName(_match.Rules.FirstInRound(state.RoundNumber)) + ".")}\nДо победы в матче — {_match.Rules.WinsNeeded} раунда.",
                    "Следующий раунд", () => StartCoroutine(BattleToAuction()));
            }
        }

        private IEnumerator BattleToAuction()
        {
            InTransition = true;
            var events = _match.NextRound();
            if (_match.State.Phase == MatchPhase.PerkChoice) yield return ChoosePerk(result => events = result);
            var battleGo = _battle.gameObject;
            yield return Together(
                Slide(battleGo.transform, Vector3.left * _slideDistance),
                Fade(Group(_battle.Presentation.Hud.gameObject), 0f));
            Destroy(battleGo);
            _battle = null;
            yield return ShowAuction(events, slideIn: true);
        }

        /// <summary>Перк после раунда: человек выбирает кнопкой, бот — по приоритету. Итог — события старта раунда.</summary>
        private IEnumerator ChoosePerk(System.Action<IReadOnlyList<IGameEvent>> done)
        {
            var state = _match.State;
            var loser = state.LastLoser.Value;
            PerkId perk = default;
            PlayerId? first = null;
            if (loser == _humanSide)
            {
                var panel = PerkPanel.Create(CreateOverlay().transform, _visualConfig);
                bool picked = false;
                panel.ShowPerks(state.PerkOptions, _match.Rules.Experimental, p => { perk = p; picked = true; });
                yield return new WaitUntil(() => picked);
                if (perk == PerkId.Initiative)
                {
                    bool answered = false;
                    panel.ShowFirstPlayer("Я", _visualConfig.SideName(_humanSide.Opponent()), me => { first = me ? _humanSide : _humanSide.Opponent(); answered = true; });
                    yield return new WaitUntil(() => answered);
                }
                panel.Close();
            }
            else
            {
                perk = Fortuna.AI.PerkChooser.Choose(state.PerkOptions);
                if (perk == PerkId.Initiative) first = Fortuna.AI.PerkChooser.FirstFor(loser);
            }
            done(_match.ChoosePerk(perk, first));
        }

        /// <summary>Строка-причина для боя, оконченного по лимиту ходов (иначе пусто).</summary>
        private string TurnLimitText(RoundEnded e)
        {
            if (e.Reason != BattleEndReason.TurnLimit || _match.Battle == null) return "";
            var battle = _match.Battle.State;
            int mine = battle.GetGeneral(_humanSide)?.Hp ?? 0;
            int theirs = battle.GetGeneral(_humanSide.Opponent())?.Hp ?? 0;
            string verdict = mine == theirs ? "поровну" : mine > theirs ? "больше у вас" : "больше у соперника";
            return $"Лимит ходов ({_match.Rules.Battle.TurnLimit}): HP генералов {mine} : {theirs} — {verdict}.\n";
        }

        private string FirstName(PlayerId side) => side == _humanSide ? "вы" : _visualConfig.SideName(side).ToLowerInvariant();

        // ---------- Анимации перехода ----------

        private IEnumerator Slide(Transform target, Vector3 to)
        {
            var from = target.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / _slideSeconds)
            {
                target.position = Vector3.LerpUnclamped(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            target.position = to;
        }

        private IEnumerator MoveCamera((Vector3 pos, Quaternion rot) from, (Vector3 pos, Quaternion rot) to)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / _slideSeconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                _camera.transform.SetPositionAndRotation(Vector3.Lerp(from.pos, to.pos, k), Quaternion.Slerp(from.rot, to.rot, k));
                yield return null;
            }
            SetCamera(to);
        }

        private IEnumerator Fade(CanvasGroup group, float to) => Fade(group, to, _slideSeconds * 0.6f);

        private IEnumerator Fade(CanvasGroup group, float to, float seconds)
        {
            float from = group.alpha;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                group.alpha = Mathf.Lerp(from, to, t);
                yield return null;
            }
            group.alpha = to;
        }

        private IEnumerator Together(params IEnumerator[] routines)
        {
            var running = new List<Coroutine>();
            foreach (var routine in routines) running.Add(StartCoroutine(routine));
            foreach (var coroutine in running) yield return coroutine;
        }

        private (Vector3, Quaternion) CameraPose() => (_camera.transform.position, _camera.transform.rotation);

        private void SetCamera((Vector3 pos, Quaternion rot) pose) => _camera.transform.SetPositionAndRotation(pose.pos, pose.rot);

        private static CanvasGroup Group(GameObject canvas)
        {
            var group = canvas.GetComponent<CanvasGroup>();
            return group != null ? group : canvas.AddComponent<CanvasGroup>();
        }

        // ---------- Сцена ----------

        private void BuildTable()
        {
            var root = new GameObject("Table").transform;
            root.SetParent(transform, false);
            _table = root;
            TableProps.Tabletop(root, Vector3.zero, AuctionTableView.TableSize, _visualConfig);
            TableProps.Candles(root, AuctionTableView.CandlePositions(_visualConfig), _visualConfig);
            TableProps.Decor(root, _visualConfig.AuctionDecor, Vector3.zero);
        }

        private GameObject CreateOverlay()
        {
            var root = new GameObject("MatchOverlay");
            root.transform.SetParent(transform, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();
            return root;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }
}
