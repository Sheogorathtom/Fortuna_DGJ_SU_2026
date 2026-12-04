using Fortuna.Game.Config;
using Fortuna.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Fortuna.Game.Presentation
{
    /// <summary>
    /// Скорость анимаций боя 1x / 2x / 3x (по умолчанию VisualConfig.DefaultAnimationSpeed = 2x) и пропуск текущей
    /// анимации кликом. Правил не меняет: ускоряется только время показа (Time.timeScale), ядро о нём не знает.
    /// Показ разыгранной карты идёт в реальном времени и пропускается своим кликом.
    /// </summary>
    public sealed class AnimationSpeedControl : MonoBehaviour
    {
        private VisualConfig _config;
        private EventPlayer _events;
        private CardShowcasePresenter _showcase;
        private TextMeshProUGUI _label;
        private int _speed;
        private bool _skipping;

        public int Speed => _speed;

        public static AnimationSpeedControl Install(GameObject host, VisualConfig config, EventPlayer events, BattleHud hud, CardShowcasePresenter showcase)
        {
            var control = host.AddComponent<AnimationSpeedControl>();
            control._config = config;
            control._events = events;
            control._showcase = showcase;
            control._speed = Mathf.Clamp(config.DefaultAnimationSpeed, 1, 3);
            var button = UiFactory.Button("Speed", hud.transform, Vector2.zero, Vector2.zero, new Vector2(28, 110), new Vector2(210, 48),
                new Color(0.2f, 0.2f, 0.25f, 0.9f), "", 22);
            control._label = button.GetComponentInChildren<TextMeshProUGUI>();
            button.onClick.AddListener(control.Cycle);
            events.ItemCompleted += control.EndSkip;
            events.Idle += control.EndSkip;
            control.Apply();
            return control;
        }

        /// <summary>1x → 2x → 3x → 1x.</summary>
        public void Cycle()
        {
            _speed = _speed % 3 + 1;
            Apply();
        }

        private void EndSkip()
        {
            if (!_skipping) return;
            _skipping = false;
            Apply();
        }

        private void Apply()
        {
            if (_label != null) _label.text = $"Скорость {_speed}x";
            Time.timeScale = _skipping ? _config.SkipSpeed : _speed;
        }

        private void Update()
        {
            if (_skipping || _events == null || !_events.IsBusy) return;
            if (_showcase != null && _showcase.IsShowing) return; // клик пропускает показ карты
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return; // кнопки HUD
            _skipping = true;
            Apply();
        }

        private void OnDestroy()
        {
            if (_events != null)
            {
                _events.ItemCompleted -= EndSkip;
                _events.Idle -= EndSkip;
            }
            Time.timeScale = 1f;
        }
    }
}
