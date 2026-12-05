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
            var panel = UiFactory.Panel("CardPopup", canvas, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(340, 170),
                new Color(config.PaperColor.r, config.PaperColor.g, config.PaperColor.b, 0.97f));
            panel.raycastTarget = false;
            var popup = panel.gameObject.AddComponent<CardPopup>();
            // Раскладка сверху вниз: заголовок 14–48, текст с 60 до низа с отступом; ширина текста 290, края не касаются рамки.
            popup._title = UiFactory.Text("Title", panel.transform, new Vector2(0.5f, 1f), new Vector2(0, -14), new Vector2(290, 34), 24, TextAlignmentOptions.Center);
            popup._title.rectTransform.pivot = new Vector2(0.5f, 1f);
            popup._title.fontStyle = FontStyles.Bold;
            popup._title.color = config.CardInkColor;
            popup._title.outlineWidth = 0f;
            popup._title.raycastTarget = false;
            popup._title.enableAutoSizing = true;
            popup._title.fontSizeMin = 14;
            popup._title.fontSizeMax = 24;
            popup._body = UiFactory.Text("Body", panel.transform, new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(290, 100), 18, TextAlignmentOptions.Top);
            popup._body.rectTransform.pivot = new Vector2(0.5f, 1f);
            popup._body.color = config.CardInkColor;
            popup._body.outlineWidth = 0f;
            popup._body.raycastTarget = false;
            popup._body.enableAutoSizing = true;
            popup._body.fontSizeMin = 12;
            popup._body.fontSizeMax = 18;
            popup._body.textWrappingMode = TextWrappingModes.Normal;
            panel.gameObject.SetActive(false);
            return popup;
        }

        /// <summary>Показать над картой: название и короткое описание (для юнитов и способностей).</summary>
        public void Show(CardData card, Vector3 worldPosition, Fortuna.Core.Match.ExperimentalRules ex = null)
        {
            _title.text = card.DisplayName;
            _body.text = CardText.Brief(card, ex);
            transform.position = worldPosition;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
