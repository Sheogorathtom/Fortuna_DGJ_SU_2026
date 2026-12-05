using System;
using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Core.Auction;
using Fortuna.Core.Cards;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Match;
using Fortuna.Game.Config;
using Fortuna.Game.Data;
using Fortuna.Game.Presentation;
using Fortuna.Game.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fortuna.Game.Auction
{
    /// <summary>
    /// Точка сборки сцены аукциона: матч из MatchConfig, стол, экранный слой, презентеры событий.
    /// Единственный вход для команд игрока и бота — Execute; события ядра уходят в очередь анимаций.
    /// В сцене матча его создаёт и сносит MatchController; отдельная сцена Auction.unity — для отладки.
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
        [Tooltip("Отдельная сцена аукциона: сам создаёт матч и стол. В сцене матча выключено — им управляет MatchController.")]
        [SerializeField] private bool _standalone = true;

        public MatchEngine Match { get; private set; }
        public AuctionEngine Engine => Match?.Auction;
        public CardCatalog Catalog { get; private set; }
        public MatchConfig Config => _config;
        public EventPlayer Events { get; private set; }
        public AuctionTableView Table { get; private set; }
        public AuctionHud Hud { get; private set; }
        public bool Standalone => _standalone;
        /// <summary>Звуки аукциона: события — через SoundPresenters, клики по кнопкам — из ввода.</summary>
        public SoundPlayer Sound { get; private set; }

        /// <summary>Ввод заблокирован извне (переход между фазами): игрок и бот ждут.</summary>
        public bool Locked { get; set; }

        /// <summary>Идут анимации или переход — команды ждут.</summary>
        public bool IsBusy => Locked || (Events != null && Events.IsBusy);

        /// <summary>Сцена собрана, события старта ещё не проиграны: подключаются ввод и бот.</summary>
        public event Action<AuctionController> Initialized;

        /// <summary>Игрок закрыл итог аукциона («К бою») — в сцене матча начинается переход.</summary>
        public event Action Completed;

        /// <summary>Настройка из MatchController (вызывать сразу после AddComponent, до Start).</summary>
        public void Configure(VisualConfig visual, MatchConfig config, AuctionCameraRig cameraRig)
        {
            _visualConfig = visual;
            _config = config;
            _cameraRig = cameraRig;
            _standalone = false;
            UiFactory.Use(visual);
        }

        private void Start()
        {
            if (!_standalone) return;
            if (_visualConfig == null)
            {
                Debug.LogError("AuctionController: VisualConfig is not assigned.", this);
                enabled = false;
                return;
            }
            UiFactory.Use(_visualConfig); // отдельная сцена аукциона: спрайты UI задаём здесь

            var rules = _config != null ? _config.ToMatchRules() : new MatchRules();
            var match = new MatchEngine(rules, _seed == 0 ? (int?)null : _seed);
            Begin(match, match.Start());
        }

        /// <summary>Показать аукцион текущего раунда матча. Всё созданное — дочернее, снос раунда = Destroy(gameObject).</summary>
        public void Begin(MatchEngine match, IEnumerable<IGameEvent> startEvents)
        {
            Match = match;
            Catalog = match.Rules.Battle.Cards;

            Table = AuctionTableView.Create(_visualConfig, Catalog, transform, withTable: _standalone);
            if (_cameraRig != null) _cameraRig.Fit();
            Hud = AuctionHud.Create(_visualConfig, match.Rules.Auction.CardsPerPlayer);
            Hud.transform.SetParent(transform, false);
            Hud.SummaryButton.onClick.AddListener(() =>
            {
                if (_standalone) Restart();
                else Completed?.Invoke();
            });

            Events = GetComponent<EventPlayer>();
            new AuctionPresenters(this, _visualConfig).Install(Events);
            Sound = new SoundPlayer(_visualConfig.Sounds, transform);
            new SoundPresenters(Sound, _visualConfig.Sounds).Install(Events);
            Initialized?.Invoke(this);

            Events.Enqueue(startEvents);
        }

        public CommandResult Execute(IAuctionCommand command)
        {
            var result = Match.Execute(command);
            if (result.IsAccepted) Events.Enqueue(result.Events);
            else Debug.LogWarning($"Auction command {command.GetType().Name} rejected: {result.Validation}");
            return result;
        }

        /// <summary>Отдельная сцена: новый аукцион — перезагрузка сцены.</summary>
        public void Restart() => SceneManager.LoadScene(gameObject.scene.buildIndex >= 0 ? gameObject.scene.buildIndex : 0);
    }
}
