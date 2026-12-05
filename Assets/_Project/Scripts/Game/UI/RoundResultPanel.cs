using System;
using Fortuna.Game.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>Экран между раундами «на бумаге»: итог раунда, сцена ничьей, конец матча. Одна кнопка «дальше».</summary>
    public sealed class RoundResultPanel : MonoBehaviour
    {
        private VisualConfig _config;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _body;
        private TextMeshProUGUI _score;
        private Button _button;
        private TextMeshProUGUI _buttonLabel;
        private Action _onClick;

        public bool IsShown => gameObject.activeSelf;

        public static RoundResultPanel Create(Transform canvas, VisualConfig config)
        {
            var overlay = UiFactory.Overlay("RoundResult", canvas, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.6f));
            var rect = overlay.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var panel = overlay.gameObject.AddComponent<RoundResultPanel>();
            panel._config = config;
            panel.Build();
            overlay.gameObject.SetActive(false);
            return panel;
        }

        private void Build()
        {
            var center = new Vector2(0.5f, 0.5f);
            var paper = UiFactory.Panel("Paper", transform, center, center, new Vector2(0, 20), new Vector2(1000, 560), _config.PaperColor);
            paper.raycastTarget = false;

            _title = Ink("Title", new Vector2(0, 190), new Vector2(940, 120), 92, true);
            _score = Ink("Score", new Vector2(0, 90), new Vector2(940, 70), 52, true);
            _body = Ink("Body", new Vector2(0, -20), new Vector2(900, 140), 32, false);

            _button = UiFactory.Button("Continue", transform, center, center, new Vector2(0, -170), new Vector2(420, 96), _config.EndTurnColor, "", 40);
            _buttonLabel = _button.GetComponentInChildren<TextMeshProUGUI>();
            _buttonLabel.color = _config.PaperInkColor;
            _buttonLabel.outlineWidth = 0f;
            _button.onClick.AddListener(() =>
            {
                gameObject.SetActive(false);
                var action = _onClick;
                _onClick = null;
                action?.Invoke();
            });
        }

        public void Show(string title, Color titleColor, string score, string body, string button, Action onClick)
        {
            _title.text = title;
            _title.color = Color.Lerp(_config.PaperInkColor, titleColor, 0.6f);
            _score.text = score;
            _body.text = body;
            _buttonLabel.text = button;
            _onClick = onClick;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        private TextMeshProUGUI Ink(string name, Vector2 position, Vector2 size, float fontSize, bool bold)
        {
            var text = UiFactory.Text(name, transform, new Vector2(0.5f, 0.5f), position, size, fontSize, TextAlignmentOptions.Center);
            text.color = _config.PaperInkColor;
            text.outlineWidth = 0f;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.enableAutoSizing = true;
            text.fontSizeMin = 16;
            text.fontSizeMax = fontSize;
            return text;
        }
    }
}
