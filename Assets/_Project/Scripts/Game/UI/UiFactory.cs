using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>Мелкие фабрики uGUI-элементов, чтобы прототипный UI собирался из кода одинаково.</summary>
    public static class UiFactory
    {
        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size,
            float fontSize, TextAlignmentOptions alignment, Vector2? pivot = null)
        {
            var rect = Rect(name, parent, anchor, pivot ?? new Vector2(0.5f, 0.5f), position, size);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(0, 0, 0, 200);
            return text;
        }

        /// <summary>Текст, растянутый на весь родитель (с отступом).</summary>
        public static TextMeshProUGUI FillText(string name, Transform parent, float fontSize, TextAlignmentOptions alignment, float padding = 8f)
        {
            var text = Text(name, parent, Vector2.zero, Vector2.zero, Vector2.zero, fontSize, alignment);
            var rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
            return text;
        }

        public static Image Panel(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color color)
        {
            var image = Rect(name, parent, anchor, pivot, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Button Button(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            Color color, string label, float fontSize)
        {
            var image = Panel(name, parent, anchor, pivot, position, size, color);
            var button = image.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
            button.colors = colors;

            var text = FillText("Label", image.transform, fontSize, TextAlignmentOptions.Center);
            text.text = label;
            text.fontStyle = FontStyles.Bold;
            return button;
        }
    }
}
