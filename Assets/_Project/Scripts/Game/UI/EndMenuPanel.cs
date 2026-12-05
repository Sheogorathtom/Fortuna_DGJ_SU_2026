using System;
using Fortuna.Game.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>Конец матча: победа (душа спасена) или поражение (душа достаётся дьяволу), «Играть снова» и «Выйти».</summary>
    public sealed class EndMenuPanel : MonoBehaviour
    {
        private VisualConfig _config;
        private Image _black;
        private Image _picture;
        private Image _devil;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _score;
        private TextMeshProUGUI _quote;
        private CanvasGroup _group;
        private Action _again;
        private Action _quit;

        public static EndMenuPanel Create(Transform canvas, VisualConfig config)
        {
            var back = UiFactory.Overlay("EndMenu", canvas, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Color.black);
            var rect = back.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var panel = back.gameObject.AddComponent<EndMenuPanel>();
            panel._config = config;
            panel._black = back;
            panel.Build();
            back.gameObject.SetActive(false);
            return panel;
        }

        private void Build()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            var center = new Vector2(0.5f, 0.5f);
            _picture = Picture("Vessel", new Vector2(420, 560), new Vector2(-560, 20));
            _devil = Picture("Devil", new Vector2(360, 360), new Vector2(560, 150));
            _title = UiFactory.Text("Title", transform, center, new Vector2(0, 320), new Vector2(1500, 160), 110, TextAlignmentOptions.Center);
            _title.fontStyle = FontStyles.Bold;
            _score = UiFactory.Text("Score", transform, center, new Vector2(0, 210), new Vector2(1000, 70), 46, TextAlignmentOptions.Center);
            _score.color = _config.DialogueTextColor;
            _quote = UiFactory.Text("Quote", transform, center, new Vector2(0, 40), new Vector2(760, 280), 40, TextAlignmentOptions.Center);
            _quote.color = _config.DialogueTextColor;
            _quote.fontStyle = FontStyles.Italic;
            Make("Play again", new Vector2(-270, -280), () => _again?.Invoke());
            Make("Quit", new Vector2(270, -280), () => _quit?.Invoke());
        }

        private void Make(string label, Vector2 position, Action action)
        {
            var center = new Vector2(0.5f, 0.5f);
            var button = UiFactory.Button(label, transform, center, center, position, new Vector2(480, 96), _config.DialogueBoxColor, label, 48);
            button.GetComponentInChildren<TextMeshProUGUI>().color = _config.DialogueTextColor;
            button.onClick.AddListener(() => action());
        }

        private Image Picture(string name, Vector2 size, Vector2 position)
        {
            var image = UiFactory.Rect(name, transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size).gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        public void Show(bool won, string score, Action again, Action quit)
        {
            _title.text = won ? "SOUL SAVED" : "YOU ARE MINE";
            _title.color = won ? new Color(0.95f, 0.95f, 1f) : new Color(0.85f, 0.12f, 0.1f);
            _score.text = score;
            _quote.text = won
                ? "You won... Very well, leave, traveler. But the dark remembers everyone who looks in."
                : "The vessel has cracked, and your soul now serves me. Welcome to my retinue, traveler.";
            _picture.sprite = won ? _config.VesselSprite : _config.VesselBrokenSprite;
            _devil.sprite = _config.DevilFrames != null && _config.DevilFrames.Length > 0 ? _config.DevilFrames[won ? 0 : _config.DevilFrames.Length - 1] : null;
            _devil.color = won ? new Color(1f, 1f, 1f, 0.4f) : Color.white;

            _again = again;
            _quit = quit;

            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            StartCoroutine(FadeIn());
        }

        private System.Collections.IEnumerator FadeIn()
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 1.2f)
            {
                _group.alpha = Mathf.SmoothStep(0f, 1f, t);
                yield return null;
            }
            _group.alpha = 1f;
        }
    }
}
