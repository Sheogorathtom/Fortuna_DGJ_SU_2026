using System.Linq;
using Fortuna.Core;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Game.Bot;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Fortuna.Game.Debugging
{
    /// <summary>
    /// Отладка: случайные разрешённые действия за сторону игрока (сторону бота ведёт BotController).
    /// Пробел — одно действие, Enter — автоигра, R — новая партия.
    /// </summary>
    [RequireComponent(typeof(BattleController))]
    public sealed class DebugAutoPlayer : MonoBehaviour
    {
        [Range(0f, 1f)] [SerializeField] private float _endTurnChance = 0.15f;
        [SerializeField] private float _autoDelay = 0.2f;
        [SerializeField] private bool _autoPlayOnStart;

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
                if (keyboard.rKey.wasPressedThisFrame) { SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); return; }
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) _auto = !_auto;
                if (keyboard.spaceKey.wasPressedThisFrame) TryStep();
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

            var nonEnd = actions.Where(a => !(a is EndTurnCommand) && !(a is ReplaceCommand)).ToList();
            var action = nonEnd.Count > 0 && _random.NextDouble() > _endTurnChance
                ? nonEnd[_random.Next(nonEnd.Count)]
                : actions.First(a => a is EndTurnCommand);

            _battle.Execute(action);
            return true;
        }
    }
}
