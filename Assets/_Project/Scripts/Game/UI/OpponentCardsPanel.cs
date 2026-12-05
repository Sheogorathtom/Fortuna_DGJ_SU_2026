using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Core.Cards;
using Fortuna.Game.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>Кнопка «Карты»: сверху мои карты боя (рука и колода), снизу карты соперника. Наведение увеличивает карту, клик по фону — закрыть. Правил не меняет.</summary>
    public sealed class OpponentCardsPanel
    {
        private const float Scale = 0.8f;
        private const float Zoom = 1.6f;

        private readonly Transform _canvas;
        private readonly VisualConfig _config;
        private readonly PlayerId _me;
        private RectTransform _layer;

        public OpponentCardsPanel(Transform canvas, VisualConfig config, PlayerId me, System.Func<PlayerId, PlayerState> source)
        {
            _canvas = canvas;
            _config = config;
            _me = me;
            var button = UiFactory.Button("Cards", canvas, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -430), new Vector2(300, 48),
                new Color(0.2f, 0.2f, 0.25f, 0.9f), "Cards", 22);
            button.onClick.AddListener(() => Toggle(source));
            var click = button.GetComponent<Presentation.UiButtonSound>();
            if (click != null) click.PlayClick = false; // у кнопки свои звуки открытия и закрытия панели
        }

        private void Toggle(System.Func<PlayerId, PlayerState> source)
        {
            if (_layer != null)
            {
                Object.Destroy(_layer.gameObject);
                _layer = null;
                Presentation.UiSounds.PanelClose();
                return;
            }
            Presentation.UiSounds.PanelOpen();

            _layer = UiFactory.Rect("Cards Panel", _canvas, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _layer.anchorMin = Vector2.zero;
            _layer.anchorMax = Vector2.one;
            _layer.sizeDelta = Vector2.zero;
            _layer.SetAsLastSibling();
            var backdrop = _layer.gameObject.AddComponent<Image>();
            backdrop.color = new Color(0f, 0f, 0f, 0.75f);
            var close = _layer.gameObject.AddComponent<Button>();
            close.targetGraphic = backdrop;
            close.onClick.AddListener(() => Toggle(source));

            var top = UiFactory.Text("Title", _layer, new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(1400, 50), 34, TextAlignmentOptions.Center);
            top.text = "Cards (hover to enlarge, click background to close)";
            var rows = new List<RectTransform>();
            BuildRow(source(_me), _me, "Your cards", 230f, rows);
            BuildRow(source(_me.Opponent()), _me.Opponent(), "Devil's cards", -170f, rows);
        }

        private void BuildRow(PlayerState player, PlayerId side, string caption, float y, List<RectTransform> rows)
        {
            var cards = new List<CardInstance>(player.Hand);
            cards.AddRange(player.Deck);

            var label = UiFactory.Text("Caption", _layer, new Vector2(0.5f, 0.5f), new Vector2(0, y + 190f * Scale + 20f), new Vector2(900, 40), 28, TextAlignmentOptions.Center);
            label.text = $"{caption}: {cards.Count} (in hand {player.Hand.Count})";

            float step = (CardFace.Size.x + 14f) * Scale;
            float start = -(cards.Count - 1) * step * 0.5f;
            for (int i = 0; i < cards.Count; i++)
            {
                var face = CardFace.Build(_layer, $"Card {cards[i].Definition.Id}", cards[i].Definition, _config, side);
                var root = face.Root;
                var home = new Vector2(start + i * step, y);
                root.anchoredPosition = home;
                root.localScale = Vector3.one * Scale;
                var hover = root.gameObject.AddComponent<CardHover>();
                hover.Entered = () =>
                {
                    Presentation.UiSounds.CardPreview();
                    root.SetAsLastSibling();
                    root.localScale = Vector3.one * Zoom;
                    root.anchoredPosition = new Vector2(home.x, y > 0 ? y - 60f : y + 60f); // не уходит за край экрана
                };
                hover.Exited = () => { root.localScale = Vector3.one * Scale; root.anchoredPosition = home; };
            }
        }
    }
}
