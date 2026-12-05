using System.Linq;
using Fortuna.Core;
using Fortuna.Core.Cards;
using Fortuna.Core.Effects;
using Fortuna.Game.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>
    /// Лицо карты (итерация 3, «Визуал и аудио» §4): картинка карты из VisualConfig, поверх — только текст игры.
    /// Юнит: мана слева вверху, внизу АТК и HP. Способность: мана, внизу — эффект, схема области и длительность.
    /// Особая способность юнита — во всплывающем окне (CardPopup), не на карте. Одно и то же в руке, у соперника,
    /// в показе крупным планом. Все надписи — цвет CardInkColor.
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
                // Свет лампы над столом: сверху чуть светлее, снизу темнее — карта выглядит частью освещённого стола.
                if (config.CardLampStrength > 0f)
                {
                    var lamp = new GameObject("Lamp", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                    lamp.rectTransform.SetParent(face.Root, false);
                    lamp.rectTransform.anchorMin = Vector2.zero;
                    lamp.rectTransform.anchorMax = Vector2.one;
                    lamp.rectTransform.offsetMin = new Vector2(5, 5);
                    lamp.rectTransform.offsetMax = new Vector2(-5, -5);
                    lamp.texture = LampTexture();
                    lamp.color = new Color(1f, 1f, 1f, config.CardLampStrength);
                    lamp.raycastTarget = false;
                }
            }
            else
            {
                face.Background = UiFactory.Panel("Paper", face.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Size - new Vector2(10, 10),
                    new Color(config.PaperColor.r, config.PaperColor.g, config.PaperColor.b, 1f));
                face.Background.raycastTarget = false;
            }

            // Мана — левый верхний угол (в текстуре там пустая рамка).
            var costText = UiFactory.Text("Cost", face.Root, new Vector2(0.5f, 0.5f), At(0.17f, 0.11f), new Vector2(44, 40), 34, TextAlignmentOptions.Center);
            costText.text = definition.ManaCost.ToString();
            costText.fontStyle = FontStyles.Bold;
            costText.color = ink;
            costText.outlineWidth = 0f;
            costText.raycastTarget = false;
            face.CostText = costText;

            if (definition.Kind == CardKind.Unit)
            {
                // Только числа: АТК — левая нижняя рамка, HP — правая.
                InkText(config, face.Root, "AttackLabel", "АТК", At(0.21f, 0.79f), new Vector2(60, 18), 13, false);
                InkText(config, face.Root, "Attack", definition.UnitStats.Attack.ToString(), At(0.21f, 0.88f), new Vector2(60, 36), 34, true);
                InkText(config, face.Root, "HpLabel", "HP", At(0.79f, 0.79f), new Vector2(60, 18), 13, false);
                InkText(config, face.Root, "Hp", definition.UnitStats.MaxHp.ToString(), At(0.79f, 0.88f), new Vector2(60, 36), 34, true);
            }
            else
            {
                AreaDiagram(config, face.Root, definition);
                var textX = definition.Area == null ? 0.5f : 0.68f;
                var width = definition.Area == null ? 150f : 80f;
                InkText(config, face.Root, "Number", CardText.MainNumber(definition), At(textX, 0.77f), new Vector2(width, 30), 26, true);
                InkText(config, face.Root, "Label", CardText.ShortLabel(definition), At(textX, 0.865f), new Vector2(width, 18), 14, false);
                var area = CardText.ShortArea(definition);
                var detail = (area.Length > 0 ? area + " · " : "") + CardText.ShortDuration(definition);
                InkText(config, face.Root, "Detail", detail, At(textX, 0.935f), new Vector2(width, 16), 12, false);
            }
            return face;
        }

        private static Texture2D _lamp;

        /// <summary>Градиент освещения: сверху белый лёгкий свет, снизу тень. Строится один раз.</summary>
        private static Texture2D LampTexture()
        {
            if (_lamp != null) return _lamp;
            _lamp = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 64; y++)
            {
                float t = y / 63f; // 0 — низ, 1 — верх
                float alpha = t > 0.5f ? Mathf.Lerp(0f, 0.22f, (t - 0.5f) * 2f) : Mathf.Lerp(0.45f, 0f, t * 2f);
                _lamp.SetPixel(0, y, t > 0.5f ? new Color(1f, 0.97f, 0.9f, alpha) : new Color(0f, 0f, 0f, alpha));
            }
            _lamp.Apply();
            return _lamp;
        }

        /// <summary>Положение на картинке: u, v в долях от левого верхнего угла (v сверху вниз).</summary>
        private static Vector2 At(float u, float v) => new Vector2((u - 0.5f) * Size.x, (0.5f - v) * Size.y);

        /// <summary>Схема области способности на поле 5×5 — та же, что на карте аукциона.</summary>
        private static void AreaDiagram(VisualConfig config, RectTransform root, CardData card)
        {
            if (card.Area == null) return;
            const int n = 5;
            const float cell = 8f;
            var board = new Fortuna.Core.Board(n, n);
            var cells = card.Area.GetCells(board, new GridPos(n / 2, n / 2), 0).ToList();
            var hit = config.CardInkColor;
            var empty = new Color(config.CardInkColor.r, config.CardInkColor.g, config.CardInkColor.b, 0.18f);
            var center = At(0.22f, 0.84f);
            foreach (var pos in board.AllCells())
            {
                var position = center + new Vector2((pos.Col - (n - 1) * 0.5f) * cell, (pos.Row - (n - 1) * 0.5f) * cell * -1f);
                var image = UiFactory.Panel($"Cell {pos.Col},{pos.Row}", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, Vector2.one * (cell - 1.5f),
                    cells.Contains(pos) ? hit : empty);
                image.raycastTarget = false;
            }
        }

        private static TextMeshProUGUI InkText(VisualConfig config, Transform parent, string name, string value, Vector2 position, Vector2 size,
            float fontSize, bool bold)
        {
            var text = UiFactory.Text(name, parent, new Vector2(0.5f, 0.5f), position, size, fontSize, TextAlignmentOptions.Center);
            text.text = value;
            text.color = config.CardInkColor;
            text.outlineWidth = 0f;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.enableAutoSizing = true;
            text.fontSizeMin = 8;
            text.fontSizeMax = fontSize;
            text.raycastTarget = false;
            return text;
        }
    }
}
