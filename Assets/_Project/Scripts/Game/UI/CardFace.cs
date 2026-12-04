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
    /// <summary>Лицо карты боя «на старой бумаге»: рамка, цена, название, тип или схема области, текст, статы.
    /// Одно и то же в руке и в показе крупным планом (итерация 2, §2.3).</summary>
    public sealed class CardFace
    {
        public static readonly Vector2 Size = new Vector2(170, 236);

        public RectTransform Root { get; private set; }
        public Image Frame { get; private set; }
        public Image Background { get; private set; }
        public TextMeshProUGUI CostText { get; private set; }

        /// <summary>Показать цену с учётом скидки (Сноровка): зелёная, если дешевле базовой.</summary>
        public void SetCost(int cost, int baseCost)
        {
            CostText.text = cost.ToString();
            CostText.color = cost < baseCost ? new Color(0.6f, 1f, 0.6f) : Color.white;
        }

        public static CardFace Build(Transform parent, string name, CardData definition, VisualConfig config, PlayerId side)
        {
            var ink = config.PaperInkColor;
            var face = new CardFace();
            face.Root = UiFactory.Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Size);
            face.Frame = face.Root.gameObject.AddComponent<Image>();
            face.Frame.color = Color.Lerp(ink, config.PaperColor, 0.4f);
            face.Background = UiFactory.Panel("Paper", face.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Size - new Vector2(10, 10),
                WithAlpha(config.PaperColor, 1f));
            face.Background.raycastTarget = false;

            var root = face.Root;
            var cost = UiFactory.Panel("Cost", root, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(24, -24), new Vector2(48, 48), config.CostBadgeColor);
            cost.raycastTarget = false;
            var costText = UiFactory.FillText("Value", cost.transform, 32, TextAlignmentOptions.Center, 0f);
            costText.text = definition.ManaCost.ToString();
            face.CostText = costText;
            costText.fontStyle = FontStyles.Bold;
            costText.outlineWidth = 0f;

            var title = InkText(config, root, "Name", definition.DisplayName, new Vector2(0.5f, 1f), new Vector2(20, -26), new Vector2(116, 40), 24, true);
            title.fontSizeMin = 13;

            if (definition.Kind == CardKind.Unit)
            {
                var kind = UiFactory.Panel("UnitStripe", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(150, 60),
                    WithAlpha(config.SideColor(side), 0.35f));
                kind.raycastTarget = false;
                InkText(config, kind.transform, "Kind", "Юнит", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140, 50), 26, true);
            }
            else
            {
                AreaDiagram(config, root, definition);
            }

            InkText(config, root, "Description", CardText.Describe(definition), new Vector2(0.5f, 0.5f), new Vector2(0, -44), new Vector2(156, 70), 18, false);
            InkText(config, root, "Stats", definition.Kind == CardKind.Unit ? $"АТК {definition.UnitStats.Attack}  |  HP {definition.UnitStats.MaxHp}" : "Способность",
                new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(156, 30), 20, true);
            return face;
        }

        /// <summary>Схема области способности на поле 5×5 — та же, что на карте аукциона.</summary>
        private static void AreaDiagram(VisualConfig config, RectTransform root, CardData card)
        {
            if (card.Area == null) return;
            const int n = 5;
            const float cell = 13f;
            var board = new Fortuna.Core.Board(n, n);
            var cells = card.Area.GetCells(board, new GridPos(n / 2, n / 2), 0).ToList();
            var hit = AreaColor(config, card);
            var empty = Color.Lerp(config.PaperColor, config.PaperInkColor, 0.25f);
            foreach (var pos in board.AllCells())
            {
                var position = new Vector2((pos.Col - (n - 1) * 0.5f) * cell, 30 + (pos.Row - (n - 1) * 0.5f) * cell);
                var image = UiFactory.Panel($"Cell {pos.Col},{pos.Row}", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, Vector2.one * (cell - 2f),
                    cells.Contains(pos) ? hit : empty);
                image.raycastTarget = false;
            }
        }

        private static Color AreaColor(VisualConfig config, CardData card)
        {
            switch (card.Effects.FirstOrDefault())
            {
                case DamageEffect _: return WithAlpha(config.DamageTextColor * 0.85f, 1f);
                case HealEffect _: return WithAlpha(config.HealTextColor * 0.7f, 1f);
                case StunEffect _: return WithAlpha(config.StunColor * 0.85f, 1f);
                case AttackBuffEffect _: return WithAlpha(config.AttackBadgeColor * 0.85f, 1f);
                default: return WithAlpha(config.HighlightArea, 1f);
            }
        }

        private static TextMeshProUGUI InkText(VisualConfig config, Transform parent, string name, string value, Vector2 anchor, Vector2 position, Vector2 size,
            float fontSize, bool bold)
        {
            var text = UiFactory.Text(name, parent, anchor, position, size, fontSize, TextAlignmentOptions.Center);
            text.text = value;
            text.color = config.PaperInkColor;
            text.outlineWidth = 0f;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.enableAutoSizing = true;
            text.fontSizeMin = 11;
            text.fontSizeMax = fontSize;
            return text;
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
