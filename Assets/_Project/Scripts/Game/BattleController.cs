using System;
using Fortuna.AI;
using Fortuna.Core;
using Fortuna.Core.Auction;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Game.Board;
using Fortuna.Game.Config;
using Fortuna.Game.Data;
using Fortuna.Game.Presentation;
using Fortuna.Game.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

namespace Fortuna.Game
{
    /// <summary>
    /// Точка сборки сцены боя: создаёт движок правил, доску, HUD, подключает презентеры
    /// и передаёт события ядра в очередь анимаций. Единственный вход для команд от игрока и бота — Execute.
    /// </summary>
    [RequireComponent(typeof(EventPlayer))]
    public sealed class BattleController : MonoBehaviour
    {
        [SerializeField] private VisualConfig _visualConfig;
        [Tooltip("Все числа матча. Пусто — значения по умолчанию ядра.")]
        [FormerlySerializedAs("_rules")]
        [SerializeField] private MatchConfig _config;
        [Tooltip("Кто ходит первым (по GDD это задаёт раунд матча: 1 — игрок, 2 — бот, 3 — игрок).")]
        [SerializeField] private PlayerId _firstPlayer = PlayerId.Left;
        [SerializeField] private BoardCameraRig _cameraRig;
        [Tooltip("0 — случайная партия; любое другое число повторяет одну и ту же раздачу.")]
        [SerializeField] private int _seed;
        [TextArea] [SerializeField] private string _helpText = "ЛКМ — выбрать / действие   ·   ПКМ, Esc — отмена   ·   R — новая партия";

        public MatchConfig Config => _config;
        public GameEngine Engine { get; private set; }
        public EventPlayer Events { get; private set; }
        public PresentationContext Presentation { get; private set; }

        /// <summary>
        /// Сцена собрана, но события старта матча ещё не проиграны: здесь подключаются
        /// дополнительные модули (ввод игрока, рука). Подписываться — в Awake.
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

            var match = _config != null ? _config.ToMatchRules() : new Fortuna.Core.Match.MatchRules();
            var rules = match.Battle;
            Engine = GameEngine.CreateNew(rules, _seed == 0 ? (int?)null : _seed);

            var board = new GameObject("Board").AddComponent<BoardView>();
            board.Build(rules.BoardWidth, rules.BoardHeight, _visualConfig);
            if (_cameraRig != null) _cameraRig.Bind(board);

            var hud = BattleHud.Create(_visualConfig, rules, _helpText);
            var unitsRoot = new GameObject("Units").transform;
            Presentation = new PresentationContext(_visualConfig, rules, board, hud, unitsRoot);

            Events = GetComponent<EventPlayer>();
            new UnitPresenters(Presentation).Install(Events);
            new HudPresenters(Presentation).Install(Events);
            Initialized?.Invoke(this);

            Events.Enqueue(Engine.StartBattle(CreateDebugSetup(match)));
        }

        /// <summary>
        /// Временные руки, пока бой не встроен в матч (этап 8): аукцион с теми же правилами,
        /// за обе стороны торгуется бот аукциона.
        /// </summary>
        private BattleSetup CreateDebugSetup(Fortuna.Core.Match.MatchRules match)
        {
            int? seed = _seed == 0 ? (int?)null : _seed;
            var auction = AuctionEngine.CreateNew(match.Auction, seed);
            var bidder = new ValueAuctionBidder(match.Battle.Cards, _config != null ? _config.AuctionBot : null);
            auction.Start(_firstPlayer);
            for (int i = 0; i < 1000 && !auction.State.IsOver; i++)
                auction.Execute(bidder.ChooseAction(auction, auction.State.ToAct));

            return new BattleSetup(_firstPlayer, auction.CardsOf(PlayerId.Left), auction.CardsOf(PlayerId.Right));
        }

        /// <summary>Новая партия: перезагрузка сцены боя.</summary>
        public void Restart() => SceneManager.LoadScene(gameObject.scene.buildIndex);

        /// <summary>Выполнить команду в ядре и отправить её события в очередь анимаций.</summary>
        public CommandResult Execute(ICommand command)
        {
            var result = Engine.Execute(command);
            if (result.IsAccepted) Events.Enqueue(result.Events);
            else Debug.LogWarning($"Command {command.GetType().Name} rejected: {result.Validation}");
            return result;
        }
    }
}
