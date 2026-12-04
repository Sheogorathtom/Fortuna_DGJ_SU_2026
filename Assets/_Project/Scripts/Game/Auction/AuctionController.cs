using System;
using Fortuna.Core;
using Fortuna.Core.Auction;
using Fortuna.Core.Cards;
using Fortuna.Core.Engine;
using Fortuna.Core.Match;
using Fortuna.Game.Config;
using Fortuna.Game.Data;
using Fortuna.Game.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fortuna.Game.Auction
{
    /// <summary>
    /// Точка сборки сцены аукциона: матч из MatchConfig, стол, экранный слой, презентеры событий.
    /// Единственный вход для команд игрока и бота — Execute; события ядра уходят в очередь анимаций.
    /// Пока аукцион живёт отдельно: переход в бой на той же сцене — этап 8.
    /// </summary>
    [RequireComponent(typeof(EventPlayer))]
    public sealed class AuctionController : MonoBehaviour
    {
        [SerializeField] private VisualConfig _visualConfig;
        [Tooltip("Все числа матча. Пусто — значения по умолчанию ядра.")]
        [SerializeField] private MatchConfig _config;
        [SerializeField] private AuctionCameraRig _cameraRig;
        [Tooltip("0 — случайная раздача; любое другое число повторяет её.")]
        [SerializeField] private int _seed;

        public MatchEngine Match { get; private set; }
        public AuctionEngine Engine => Match?.Auction;
        public CardCatalog Catalog { get; private set; }
        public MatchConfig Config => _config;
        public EventPlayer Events { get; private set; }
        public AuctionTableView Table { get; private set; }
        public AuctionHud Hud { get; private set; }

        /// <summary>Идут анимации — команды ждут.</summary>
        public bool IsBusy => Events != null && Events.IsBusy;

        /// <summary>Сцена собрана, события старта ещё не проиграны: подключаются ввод и бот.</summary>
        public event Action<AuctionController> Initialized;

        private void Start()
        {
            if (_visualConfig == null)
            {
                Debug.LogError("AuctionController: VisualConfig is not assigned.", this);
                enabled = false;
                return;
            }

            var rules = _config != null ? _config.ToMatchRules() : new MatchRules();
            Match = new MatchEngine(rules, _seed == 0 ? (int?)null : _seed);
            Catalog = rules.Battle.Cards;

            Table = AuctionTableView.Create(_visualConfig, Catalog);
            if (_cameraRig != null) _cameraRig.Fit();
            Hud = AuctionHud.Create(_visualConfig, rules.Auction.CardsPerPlayer);
            Hud.SummaryButton.onClick.AddListener(Restart);

            Events = GetComponent<EventPlayer>();
            new AuctionPresenters(this, _visualConfig).Install(Events);
            Initialized?.Invoke(this);

            Events.Enqueue(Match.Start());
        }

        public CommandResult Execute(IAuctionCommand command)
        {
            var result = Match.Execute(command);
            if (result.IsAccepted) Events.Enqueue(result.Events);
            else Debug.LogWarning($"Auction command {command.GetType().Name} rejected: {result.Validation}");
            return result;
        }

        /// <summary>Новый аукцион (до этапа 8 — перезагрузка сцены).</summary>
        public void Restart() => SceneManager.LoadScene(gameObject.scene.buildIndex >= 0 ? gameObject.scene.buildIndex : 0);
    }
}
