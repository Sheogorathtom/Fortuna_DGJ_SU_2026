using Fortuna.Core;
using Fortuna.Core.Cards;
using Fortuna.Game.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>
    /// Лицо карты в руке: картинка карты из VisualConfig и поверх — те же надписи, что на карте аукциона
    /// (стоимость слева вверху, у юнита ATK и HP внизу, у способности — эффект и область). Коды — из CardText.
    /// Одно и то же в руке, у соперника, в показе крупным планом. Все надписи — цвет CardInkColor.
    /// </summary>
    public sealed class CardFace
    {
        public static readonly Vector2 Size = new Vector2(170, 236);

        public RectTransform Root { get; private set; }
        public Image Frame { get; private set; }
        public Graphic Background { get; private set; }
        public TextMeshProUGUI CostText { get; private set; }
        public bool HasArt { get; private set; }

        /// <summary>Показать цену с учётом скидки (Сноровка): зелёная, если дешевле базовой.</summary>
        public void SetCost(int cost, int baseCost)
        {
            CostText.text = cost.ToString();
            CostText.color = cost < baseCost ? new Color(0.1f, 0.5f, 0.1f) : Color.black;
        }

        public static CardFace Build(Transform parent, string name, CardData definition, VisualConfig config, PlayerId side)
        {
            var face = new CardFace();
            var ink = config.CardInkColor;
            face.Root = UiFactory.Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Size);
            face.Frame = face.Root.gameObject.AddComponent<Image>();
            face.Frame.color = Color.Lerp(config.PaperInkColor, config.PaperColor, 0.4f);

            var art = config.ArtFor(definition.Id);
            if (art != null)
            {
                // В текстуре спереди лицо карты (левая часть), справа — рубашка; берём только лицо.
                var raw = new GameObject("Art", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                raw.rectTransform.SetParent(face.Root, false);
                raw.rectTransform.anchorMin = Vector2.zero;
                raw.rectTransform.anchorMax = Vector2.one;
                raw.rectTransform.offsetMin = new Vector2(5, 5);
                raw.rectTransform.offsetMax = new Vector2(-5, -5);
                raw.texture = art;
                raw.uvRect = new Rect(0f, 0f, config.CardArtFrontWidth, 1f);
                raw.raycastTarget = false;
                face.Background = raw;
                face.HasArt = true;
            }
            else
            {
                face.Background = UiFactory.Panel("Paper", face.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Size - new Vector2(10, 10),
                    new Color(config.PaperColor.r, config.PaperColor.g, config.PaperColor.b, 1f));
                face.Background.raycastTarget = false;
            }

            // Стоимость — левый верхний угол рамки (положение на картинке, см. TableCard.ArtLabels).
            var costText = UiFactory.Text("Cost", face.Root, new Vector2(0.5f, 0.5f), At(0.158f, 0.10f), new Vector2(40, 36), 22, TextAlignmentOptions.Center);
            costText.text = definition.ManaCost.ToString();
            costText.fontStyle = FontStyles.Bold;
            costText.color = ink;
            costText.outlineWidth = 0f;
            costText.raycastTarget = false;
            if (config.CardFont != null) costText.font = config.CardFont;
            face.CostText = costText;

            if (definition.Kind == CardKind.Unit)
            {
                // Как на аукционе: ATK — нижняя левая рамка, HP — нижняя правая.
                InkText(config, face.Root, "Attack", "ATK " + definition.UnitStats.Attack, At(0.185f, 0.857f), new Vector2(70, 18), 14, true);
                InkText(config, face.Root, "Hp", "HP " + definition.UnitStats.MaxHp, At(0.81f, 0.857f), new Vector2(70, 18), 14, true);
            }
            else
            {
                // Нижняя панель: главное число и эффект в первой строке, область — во второй.
                var top = (CardText.EffectCode(definition) + " " + CardText.MainNumber(definition)).Trim();
                InkText(config, face.Root, "Effect", top + "\n" + CardText.AreaCode(definition), At(0.49f, 0.838f), new Vector2(130, 36), 12, true);
            }
            return face;
        }

        /// <summary>Положение на картинке: u, v в долях от левого верхнего угла (v сверху вниз).</summary>
        private static Vector2 At(float u, float v) => new Vector2((u - 0.5f) * Size.x, (0.5f - v) * Size.y);

        private static TextMeshProUGUI InkText(VisualConfig config, Transform parent, string name, string value, Vector2 position, Vector2 size,
            float fontSize, bool bold)
        {
            var text = UiFactory.Text(name, parent, new Vector2(0.5f, 0.5f), position, size, fontSize, TextAlignmentOptions.Center);
            text.text = value;
            text.color = config.CardInkColor;
            text.outlineWidth = 0f;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = false; // размер задан явно: автоподгонка на коротких надписях схлопывала текст
            text.fontSize = fontSize;
            text.raycastTarget = false;
            if (config.CardFont != null) text.font = config.CardFont;
            return text;
        }
    }
}
