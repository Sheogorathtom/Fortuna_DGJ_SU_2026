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
            _title = UiFactory.Text("Title", transform, center, new Vector2(0, 110), new Vector2(1200, 140), 110, TextAlignmentOptions.Center);
            _title.fontStyle = FontStyles.Bold;
            _subtitle = UiFactory.Text("Subtitle", transform, center, new Vector2(0, 10), new Vector2(1200, 60), 36, TextAlignmentOptions.Center);
            _subtitle.color = new Color(1f, 1f, 1f, 0.85f);

            var restart = UiFactory.Button("Restart", transform, center, center, new Vector2(0, -110), new Vector2(320, 100),
                _config.EndTurnColor, "Заново", 44);
            restart.onClick.AddListener(() => RestartClicked?.Invoke());
        }

        /// <param name="winner">null — ничья.</param>
        public void Show(PlayerId? winner, PlayerId playerSide, int turnNumber)
        {
            if (winner == null)
            {
                _title.text = "Ничья";
                _title.color = Color.white;
            }
            else if (winner == playerSide)
            {
                _title.text = "Победа!";
                _title.color = _config.SideColor(playerSide);
            }
            else
            {
                _title.text = "Поражение";
                _title.color = _config.SideColor(winner.Value);
            }
            _subtitle.text = $"Партия длилась {turnNumber} ход(ов)";
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }
    }
}
