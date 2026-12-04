using Fortuna.AI;
using Fortuna.Core;
using UnityEngine;

namespace Fortuna.Game.Bot
{
    /// <summary>
    /// Играет за одну сторону через IBotStrategy. Делает по одному действию: ждёт, пока доиграют
    /// анимации предыдущего, выдерживает паузу «на подумать» и отправляет команду тем же путём, что и игрок.
    /// Ввод игрока в это время заблокирован сам — сейчас не его ход.
    /// </summary>
    [RequireComponent(typeof(BattleController))]
    public sealed class BotController : MonoBehaviour
    {
        [SerializeField] private PlayerId _side = PlayerId.Right;
        [Tooltip("Пауза перед каждым действием бота (сек).")]
        [Min(0f)] [SerializeField] private float _actionDelay = 0.6f;

        private BattleController _battle;
        private IBotStrategy _strategy;
        private float _wait;

        public PlayerId Side => _side;

        private void Awake()
        {
            _battle = GetComponent<BattleController>();
            var config = _battle.Config;
            _strategy = new GreedyBot(config != null ? config.BattleBot : new BotWeights()); // веса — в MatchConfig
        }

        private void Update()
        {
            var engine = _battle.Engine;
            if (engine == null || engine.State.IsOver || engine.State.CurrentPlayer != _side || _battle.IsBusy)
            {
                _wait = _actionDelay;
                return;
            }

            _wait -= Time.deltaTime;
            if (_wait > 0f) return;

            _battle.Execute(_strategy.ChooseAction(engine, _side));
            _wait = _actionDelay;
        }
    }
}
