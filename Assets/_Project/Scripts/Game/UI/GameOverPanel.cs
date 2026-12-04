using System;
using Fortuna.Core;
using Fortuna.Game.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>Экран конца партии с точки зрения игрока: победа, поражение или ничья и кнопка «Заново».</summary>
    public sealed class GameOverPanel : MonoBehaviour
    {
        private VisualConfig _config;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _subtitle;

        public event Action RestartClicked;

        public static GameOverPanel Create(Transform canvas, VisualConfig config)
        {
            var overlay = UiFactory.Panel("GameOver", canvas, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.6f));
            var rect = overlay.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var panel = overlay.gameObject.AddComponent<GameOverPanel>();
            panel._config = config;
            panel.Build();
            overlay.gameObject.SetActive(false);
            return panel;
        }

        private void Build()
        {
            var center = new Vector2(0.5f, 0.5f);
            var paper = UiFactory.Panel("Paper", transform, center, center, new Vector2(0, 20), new Vector2(900, 440), _config.PaperColor);
            paper.raycastTarget = false;
            _title = UiFactory.Text("Title", transform, center, new Vector2(0, 120), new Vector2(860, 140), 104, TextAlignmentOptions.Center);
            _title.fontStyle = FontStyles.Bold;
            _title.outlineWidth = 0f;
            _subtitle = UiFactory.Text("Subtitle", transform, center, new Vector2(0, 20), new Vector2(860, 60), 34, TextAlignmentOptions.Center);
            _subtitle.color = _config.PaperInkColor;
            _subtitle.outlineWidth = 0f;

            var restart = UiFactory.Button("Restart", transform, center, center, new Vector2(0, -110), new Vector2(320, 96),
                _config.EndTurnColor, "Заново", 44);
            var label = restart.GetComponentInChildren<TextMeshProUGUI>();
            label.color = _config.PaperInkColor;
            label.outlineWidth = 0f;
            restart.onClick.AddListener(() => RestartClicked?.Invoke());
        }

        /// <param name="winner">null — ничья.</param>
        public void Show(PlayerId? winner, PlayerId playerSide, int turnNumber)
        {
            if (winner == null)
            {
                _title.text = "Ничья";
                _title.color = _config.PaperInkColor;
            }
            else if (winner == playerSide)
            {
                _title.text = "Победа!";
                _title.color = Color.Lerp(_config.PaperInkColor, _config.SideColor(playerSide), 0.6f);
            }
            else
            {
                _title.text = "Поражение";
                _title.color = Color.Lerp(_config.PaperInkColor, _config.SideColor(winner.Value), 0.6f);
            }
            _subtitle.text = $"Партия длилась {turnNumber} ход(ов)";
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }
    }
}
