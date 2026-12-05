using System;
using System.Collections.Generic;
using Fortuna.AI;
using Fortuna.Core;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Match;
using Fortuna.Game.Board;
using Fortuna.Game.Config;
using Fortuna.Game.Data;
using Fortuna.Game.Presentation;
using Fortuna.Game.UI;
using Fortuna.Game.Util;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

namespace Fortuna.Game
{
    /// <summary>
    /// Точка сборки боя: доска на тёмном столе, HUD, презентеры; события ядра — в очередь анимаций.
    /// Бой — фаза матча (GDD §1): движок боя берётся из MatchEngine, команды идут через матч, руки — из аукциона.
    /// Сцена боя отдельно (до этапа 8) сама проводит аукцион раунда ботами за обе стороны, без показа.
    /// </summary>
    [RequireComponent(typeof(EventPlayer))]
    public sealed class BattleController : MonoBehaviour
    {
        [SerializeField] private VisualConfig _visualConfig;
        [Tooltip("Все числа матча. Пусто — значения по умолчанию ядра.")]
        [FormerlySerializedAs("_rules")]
        [SerializeField] private MatchConfig _config;
        [SerializeField] private BoardCameraRig _cameraRig;
        [Tooltip("0 — случайная партия; любое другое число повторяет одну и ту же раздачу.")]
        [SerializeField] private int _seed;
        [Tooltip("Стол под доской: запас вокруг доски в клетках.")]
        [SerializeField] private Vector2 _tableMargin = new Vector2(2.2f, 1.8f);
        [Tooltip("Отдельная сцена боя: сама проводит аукцион ботами и показывает итог. В сцене матча выключено.")]
        [SerializeField] private bool _standalone = true;
        [TextArea] [SerializeField] private string _helpText = "LMB — select / act   ·   RMB, Esc — cancel   ·   Q — rotate   ·   R — new match";

        public MatchConfig Config => _config;
        public MatchEngine Match { get; private set; }
        public GameEngine Engine => Match?.Battle;
        public EventPlayer Events { get; private set; }
        public PresentationContext Presentation { get; private set; }
        /// <summary>Звуки боя: события — через SoundPresenters, клик по карте — из ввода.</summary>
        public SoundPlayer Sound { get; private set; }
        /// <summary>Показ разыгранной карты крупным планом (итерация 2, §2.3).</summary>
        public CardShowcasePresenter Showcase { get; private set; }

        /// <summary>
        /// Сцена собрана, но события старта боя ещё не проиграны: здесь подключаются
        /// дополнительные модули (ввод игрока, руки). Подписываться — в Awake.
        /// </summary>
        public event Action<BattleController> Initialized;

        public bool Standalone => _standalone;

        /// <summary>Ввод заблокирован извне (переход между фазами): игрок и бот ждут.</summary>
        public bool Locked { get; set; }

        /// <summary>Идут анимации или переход — новые команды ждут.</summary>
        public bool IsBusy => Locked || (Events != null && Events.IsBusy);

        /// <summary>Настройка из MatchController (сразу после AddComponent, до Start).</summary>
        public void Configure(VisualConfig visual, MatchConfig config, BoardCameraRig cameraRig, string helpText)
        {
            _visualConfig = visual;
            _config = config;
            _cameraRig = cameraRig;
            _helpText = helpText;
            UiFactory.Use(visual);
            _standalone = false;
        }

        private void Start()
        {
            if (!_standalone) return;
            if (_visualConfig == null)
            {
                Debug.LogError("BattleController: VisualConfig is not assigned.", this);
                enabled = false;
                return;
            }
            UiFactory.Use(_visualConfig); // отдельная сцена боя: спрайты UI задаём здесь

            var rules = _config != null ? _config.ToMatchRules() : new MatchRules();
            var match = new MatchEngine(rules, _seed == 0 ? (int?)null : _seed);
            match.Start();
            PlayAuctionByBots(match);
            Begin(match, match.BeginBattle());
        }

        /// <summary>Показать бой текущего раунда матча. startEvents — события BeginBattle (раздача, генералы, первый ход).</summary>
        public void Begin(MatchEngine match, IEnumerable<IGameEvent> startEvents)
        {
            if (match.State.Phase != MatchPhase.Battle) throw new InvalidOperationException($"Match is in phase {match.State.Phase}, not Battle.");
            Match = match;
            var rules = match.Rules.Battle;

            // Всё созданное — дочернее: в сцене матча раунд сносится целиком, а сдвиг корня «катит» доску по столу.
            var board = new GameObject("Board").AddComponent<BoardView>();
            board.transform.SetParent(transform, false);
            board.Build(rules.BoardWidth, rules.BoardHeight, _visualConfig);
            BoardDressing.BuildWalls(board.transform, board.WorldSize, _visualConfig);
            if (_standalone) BuildTable(board);
            if (_cameraRig != null) _cameraRig.Bind(board);

            var hud = BattleHud.Create(_visualConfig, rules, _helpText);
            hud.transform.SetParent(transform, false);
            hud.SetRoundInfo(RoundInfo(match, 0));
            var unitsRoot = new GameObject("Units").transform;
            unitsRoot.SetParent(transform, false);
            Presentation = new PresentationContext(_visualConfig, rules, board, hud, unitsRoot);

            Events = GetComponent<EventPlayer>();
            Showcase = new CardShowcasePresenter(Presentation);
            Showcase.Install(Events);
            new UnitPresenters(Presentation).Install(Events);
            new HudPresenters(Presentation).Install(Events);
            new BattleClockPresenters(Presentation).Install(Events);
            if (rules.Experimental.GameFeel) new GameFeelPresenters(Presentation).Install(Events);
            Sound = new SoundPlayer(_visualConfig.Sounds, transform);
            new SoundPresenters(Sound, _visualConfig.Sounds).Install(Events);
            AnimationSpeedControl.Install(gameObject, _visualConfig, Events, hud, Showcase);
            if (rules.TurnLimit > 0) Events.On<TurnStarted>(e => hud.SetRoundInfo(RoundInfo(match, e.TurnNumber)));
            Initialized?.Invoke(this);

            Events.Enqueue(startEvents);
        }

        /// <summary>«Раунд N · Счёт a : b», при лимите ходов — ещё «Ход t / limit».</summary>
        private static string RoundInfo(MatchEngine match, int turn)
        {
            var s = match.State;
            var text = s.Attempt > 1 ? $"Round {s.RoundNumber} (replay {s.Attempt - 1})" : $"Round {s.RoundNumber}";
            text += $"  ·  Score {s.WinsOf(PlayerId.Left)} : {s.WinsOf(PlayerId.Right)}";
            var battleRules = match.Battle != null ? match.Battle.Rules : match.Rules.Battle;
            if (match.Rules.Experimental.RoundGrowth)
                text += "\nMana " + battleRules.FirstPlayerStartingMana + "/" + battleRules.SecondPlayerStartingMana + ", max " + battleRules.MaxMana;
            if (s.ActivePerk != null) text += "\nPerk: " + Game.UI.PerkPanel.NameOf(s.ActivePerk.Perk);
            int limit = match.Rules.Battle.TurnLimit;
            if (limit > 0) text += $"\nTurn {turn} / {limit}";
            return text;
        }

        /// <summary>Новая партия: перезагрузка сцены боя.</summary>
        public void Restart() => SceneManager.LoadScene(gameObject.scene.buildIndex);

        /// <summary>Выполнить команду через матч и отправить её события в очередь анимаций.</summary>
        public CommandResult Execute(ICommand command)
        {
            var result = Match.Execute(command);
            if (result.IsAccepted) Events.Enqueue(result.Events);
            else Debug.LogWarning($"Command {command.GetType().Name} rejected: {result.Validation}");
            return result;
        }

        /// <summary>Аукцион раунда без показа: за обе стороны торгуется бот (только для отдельной сцены боя).</summary>
        private void PlayAuctionByBots(MatchEngine match)
        {
            var bidder = new ValueAuctionBidder(match.Rules.Battle.Cards, _config != null ? _config.AuctionBot : null);
            for (int i = 0; i < 1000 && match.State.Phase == MatchPhase.Auction; i++)
                match.Execute(bidder.ChooseAction(match.Auction, match.Auction.State.ToAct));
        }

        private void BuildTable(BoardView board)
        {
            var root = new GameObject("Table").transform;
            root.SetParent(transform, false);
            root.position = board.Center;
            var size = board.WorldSize + _tableMargin * 2f * board.CellSize;
            TableProps.Tabletop(root, Vector3.down * 0.05f, size, _visualConfig);

            float x = size.x * 0.5f - 0.5f;
            float z = size.y * 0.5f - 0.5f;
            TableProps.Candles(root, new[]
            {
                new Vector3(-x, 0f, z), new Vector3(-x + 0.45f, 0f, z + 0.15f), new Vector3(-x - 0.1f, 0f, z - 0.5f),
                new Vector3(x, 0f, z), new Vector3(x - 0.4f, 0f, z + 0.1f), new Vector3(x, 0f, -z),
            }, _visualConfig);
        }
    }
}
