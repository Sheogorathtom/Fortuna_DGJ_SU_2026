using System.Linq;
using Fortuna.Core;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Fortuna.Game.Debugging
{
    /// <summary>
    /// Отладка: случайные разрешённые действия за текущую сторону.
    /// Пробел — одно действие, Enter — автоигра за обе стороны, R — новая партия.
    /// Пока нет настоящего бота (этап 6), по умолчанию играет случайно за сторону бота.
    /// </summary>
    [RequireComponent(typeof(BattleController))]
    public sealed class DebugAutoPlayer : MonoBehaviour
    {
        [Range(0f, 1f)] [SerializeField] private float _endTurnChance = 0.15f;
        [SerializeField] private float _autoDelay = 0.2f;
        [SerializeField] private bool _autoPlayOnStart;
        [Tooltip("Временная замена бота: случайные действия за эту сторону в её ход.")]
        [SerializeField] private bool _playBotSide = true;
        [SerializeField] private PlayerId _botSide = PlayerId.Right;
        [SerializeField] private float _botDelay = 0.6f;

        private BattleController _battle;
        private System.Random _random;
        private bool _auto;
        private float _cooldown;

        private void Awake()
        {
            _battle = GetComponent<BattleController>();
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

            bool botTurn = _playBotSide && _battle.Engine != null && _battle.Engine.State.CurrentPlayer == _botSide;
            if (_auto || botTurn)
            {
                if (_battle.IsBusy) return;
                _cooldown -= Time.deltaTime;
                if (_cooldown <= 0f && TryStep()) _cooldown = _auto ? _autoDelay : _botDelay;
            }
        }

        private bool TryStep()
        {
            if (_battle.Engine == null || _battle.IsBusy || _battle.Engine.State.IsOver) return false;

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
