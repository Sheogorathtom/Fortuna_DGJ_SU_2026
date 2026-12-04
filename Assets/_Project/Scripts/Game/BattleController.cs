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
        [TextArea] [SerializeField] private string _helpText = "ЛКМ — выбрать / действие   ·   ПКМ, Esc — отмена   ·   Q — повернуть   ·   R — новая партия";

        public MatchConfig Config => _config;
        public MatchEngine Match { get; private set; }
        public GameEngine Engine => Match?.Battle;
        public EventPlayer Events { get; private set; }
        public PresentationContext Presentation { get; private set; }

        /// <summary>
        /// Сцена собрана, но события старта боя ещё не проиграны: здесь подключаются
        /// дополнительные модули (ввод игрока, руки). Подписываться — в Awake.
        /// </summary>
        public event Action<BattleController> Initialized;

        /// <summary>Идут анимации — новые команды лучше не отправлять.</summary>
        public bool IsBusy => Events != null && Events.IsBusy;

        private void Start()
        {
            if (_visualConfig == null)
            {
                Debug.LogError("BattleController: VisualConfig is not assigned.", this);
                enabled = false;
                return;
            }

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

            var board = new GameObject("Board").AddComponent<BoardView>();
            board.Build(rules.BoardWidth, rules.BoardHeight, _visualConfig);
            BuildTable(board);
            if (_cameraRig != null) _cameraRig.Bind(board);

            var hud = BattleHud.Create(_visualConfig, rules, _helpText);
            var unitsRoot = new GameObject("Units").transform;
            Presentation = new PresentationContext(_visualConfig, rules, board, hud, unitsRoot);

            Events = GetComponent<EventPlayer>();
            new UnitPresenters(Presentation).Install(Events);
            new HudPresenters(Presentation).Install(Events);
            Initialized?.Invoke(this);

            Events.Enqueue(startEvents);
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
