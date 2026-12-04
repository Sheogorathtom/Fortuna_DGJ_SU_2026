using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Core.Cards;
using Fortuna.Game.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>Кнопка «Карты соперника»: показывает все его карты боя (рука и колода). Клик — закрыть. Правил не меняет.</summary>
    public sealed class OpponentCardsPanel
    {
        private readonly Transform _canvas;
        private readonly VisualConfig _config;
        private readonly PlayerId _opponent;
        private RectTransform _layer;

        public OpponentCardsPanel(Transform canvas, VisualConfig config, PlayerId opponent, System.Func<PlayerState> source)
        {
            _canvas = canvas;
            _config = config;
            _opponent = opponent;
            var button = UiFactory.Button("Opponent Cards", canvas, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -430), new Vector2(300, 48),
                new Color(0.2f, 0.2f, 0.25f, 0.9f), "Карты соперника", 22);
            button.onClick.AddListener(() => Toggle(source()));
        }

        private void Toggle(PlayerState player)
        {
            if (_layer != null) { Object.Destroy(_layer.gameObject); _layer = null; return; }

            _layer = UiFactory.Rect("Opponent Cards Panel", _canvas, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _layer.anchorMin = Vector2.zero;
            _layer.anchorMax = Vector2.one;
            _layer.sizeDelta = Vector2.zero;
            _layer.SetAsLastSibling();
            var backdrop = _layer.gameObject.AddComponent<Image>();
            backdrop.color = new Color(0f, 0f, 0f, 0.7f);
            var close = _layer.gameObject.AddComponent<Button>();
            close.targetGraphic = backdrop;
            close.onClick.AddListener(() => Toggle(player));

            var cards = new List<CardInstance>(player.Hand);
            cards.AddRange(player.Deck);
            var title = UiFactory.Text("Title", _layer, new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(1200, 60), 40, TextAlignmentOptions.Center);
            title.text = $"Карты соперника: {cards.Count} (клик — закрыть)";

            const float scale = 0.9f;
            float step = (CardFace.Size.x + 14f) * scale;
            float start = -(cards.Count - 1) * step * 0.5f;
            for (int i = 0; i < cards.Count; i++)
            {
                var face = CardFace.Build(_layer, $"Opponent {cards[i].Definition.Id}", cards[i].Definition, _config, _opponent);
                face.Root.anchoredPosition = new Vector2(start + i * step, 0f);
                face.Root.localScale = Vector3.one * scale;
            }
        }
    }
}
