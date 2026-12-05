using System.Linq;
using Fortuna.Core;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Game.Bot;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fortuna.Game.Debugging
{
    /// <summary>
    /// Случайные разрешённые действия за сторону игрока (сторону бота ведёт BotController): посмотреть партию со стороны.
    /// Enter — автоигра вкл/выкл (есть и в полной игре); пробел — одно действие и R — новая партия только в отладочной сцене боя.
    /// </summary>
    [RequireComponent(typeof(BattleController))]
    public sealed class DebugAutoPlayer : MonoBehaviour
    {
        [Range(0f, 1f)] [SerializeField] private float _endTurnChance = 0.15f;
        [SerializeField] private float _autoDelay = 0.2f;
        [SerializeField] private bool _autoPlayOnStart;

        /// <summary>Пробел — одно случайное действие. В полной игре выключено.</summary>
        public bool AllowStep { get; set; } = true;
        /// <summary>R — перезапуск сцены. В полной игре выключено (перезапуск был бы с меню).</summary>
        public bool AllowRestart { get; set; } = true;

        private BattleController _battle;
        private BotController _bot;
        private System.Random _random;
        private bool _auto;
        private float _cooldown;

        private void Awake()
        {
            _battle = GetComponent<BattleController>();
            _bot = GetComponent<BotController>();
            _random = new System.Random();
            _auto = _autoPlayOnStart;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (AllowRestart && keyboard.rKey.wasPressedThisFrame) { _battle.Restart(); return; }
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                {
                    _auto = !_auto;
                    _battle.Presentation?.Hud?.Log(_auto ? "Auto-play ON (Enter to stop)" : "Auto-play OFF");
                }
                if (AllowStep && keyboard.spaceKey.wasPressedThisFrame) TryStep();
            }

            if (_auto && !_battle.IsBusy)
            {
                _cooldown -= Time.deltaTime;
                if (_cooldown <= 0f && TryStep()) _cooldown = _autoDelay;
            }
        }

        private bool TryStep()
        {
            if (_battle.Engine == null || _battle.IsBusy || _battle.Engine.State.IsOver) return false;
            if (_bot != null && _bot.isActiveAndEnabled && _battle.Engine.State.CurrentPlayer == _bot.Side) return false;

            var actions = LegalActions.Enumerate(_battle.Engine);
            if (actions.Count == 0) return false;

            var nonEnd = actions.Where(a => !(a is EndTurnCommand)).ToList();
            var action = nonEnd.Count > 0 && _random.NextDouble() > _endTurnChance
                ? nonEnd[_random.Next(nonEnd.Count)]
                : actions.First(a => a is EndTurnCommand);

            _battle.Execute(action);
            return true;
        }
    }
}
