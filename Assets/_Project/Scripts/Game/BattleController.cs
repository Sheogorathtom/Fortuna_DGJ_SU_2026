using System;
using Fortuna.Core;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Game.Board;
using Fortuna.Game.Config;
using Fortuna.Game.Data;
using Fortuna.Game.Presentation;
using Fortuna.Game.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        [Tooltip("Правила и колода. Пусто — значения по умолчанию из GameRules.")]
        [SerializeField] private RulesAsset _rules;
        [Tooltip("Кто ходит первым (по GDD это задаёт раунд матча: 1 — игрок, 2 — бот, 3 — игрок).")]
        [SerializeField] private PlayerId _firstPlayer = PlayerId.Left;
        [Tooltip("Размер отладочной руки, пока руки не приходят из аукциона.")]
        [Min(0)] [SerializeField] private int _debugHandSize = 7;
        [SerializeField] private BoardCameraRig _cameraRig;
        [Tooltip("0 — случайная партия; любое другое число повторяет одну и ту же раздачу.")]
        [SerializeField] private int _seed;
        [TextArea] [SerializeField] private string _helpText = "ЛКМ — выбрать / действие   ·   ПКМ, Esc — отмена   ·   R — новая партия";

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

            var rules = _rules != null ? _rules.ToRules() : new GameRules();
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

            Events.Enqueue(Engine.StartBattle(CreateDebugSetup(rules)));
        }

        /// <summary>Временные руки по 7 карт: из пула RulesAsset или примерная рука ядра. Уйдёт, когда появится аукцион.</summary>
        private BattleSetup CreateDebugSetup(GameRules rules)
        {
            if (_rules == null)
                return new BattleSetup(_firstPlayer, Fortuna.Core.Cards.DefaultCards.CreateSampleHand(), Fortuna.Core.Cards.DefaultCards.CreateSampleHand());

            var random = _seed == 0 ? new System.Random() : new System.Random(_seed);
            return new BattleSetup(_firstPlayer, _rules.CreateDebugHand(random, _debugHandSize), _rules.CreateDebugHand(random, _debugHandSize));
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
