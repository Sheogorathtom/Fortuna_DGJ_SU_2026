using Fortuna.Core.Cards;
using Fortuna.Game.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>Всплывающее окно при наведении на карту юнита: название и особая способность (на самой карте её нет).</summary>
    public sealed class CardPopup : MonoBehaviour
    {
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _body;

        public static CardPopup Create(Transform canvas, VisualConfig config)
        {
            var panel = UiFactory.Panel("CardPopup", canvas, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(300, 120),
                new Color(config.PaperColor.r, config.PaperColor.g, config.PaperColor.b, 0.97f));
            panel.raycastTarget = false;
            var popup = panel.gameObject.AddComponent<CardPopup>();
            popup._title = UiFactory.Text("Title", panel.transform, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(280, 34), 26, TextAlignmentOptions.Center);
            popup._title.fontStyle = FontStyles.Bold;
            popup._title.color = config.CardInkColor;
            popup._title.outlineWidth = 0f;
            popup._title.raycastTarget = false;
            popup._body = UiFactory.Text("Body", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(280, 70), 20, TextAlignmentOptions.Center);
            popup._body.color = config.CardInkColor;
            popup._body.outlineWidth = 0f;
            popup._body.raycastTarget = false;
            panel.gameObject.SetActive(false);
            return popup;
        }

        /// <summary>Показать над картой. Только для юнитов: у способностей вся информация уже на карте.</summary>
        public void Show(CardData card, Vector3 worldPosition)
        {
            if (card.Kind != CardKind.Unit) { Hide(); return; }
            _title.text = card.DisplayName;
            _body.text = CardText.Describe(card);
            transform.position = worldPosition;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
