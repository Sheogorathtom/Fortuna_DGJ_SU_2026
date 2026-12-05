using Fortuna.Game.Config;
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

        private static Sprite _panelSprite;
        private static Sprite _frameSprite;
        private static Sprite _dividerSprite;
        private static Color _frameColor = Color.white;
        private static Color _buttonFrameColor = Color.white;
        private static float _spriteScale = 1f;

        /// <summary>Задаёт спрайты из папки UI. Вызывается контроллерами до построения интерфейса.</summary>
        public static void Use(VisualConfig config)
        {
            _panelSprite = config.UiPanel;
            _frameSprite = config.UiFrame;
            _dividerSprite = config.UiDivider;
            _frameColor = config.UiFrameColor;
            _buttonFrameColor = config.UiButtonFrameColor;
            _spriteScale = Mathf.Max(0.1f, config.UiSpriteScale);
            Presentation.UiSounds.Use(config.Sounds);
        }

        /// <summary>Тонкий разделитель из UI-пака (divider-000), тонируется цветом.</summary>
        public static Image Divider(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color color)
        {
            var image = Rect(name, parent, anchor, pivot, position, size).gameObject.AddComponent<Image>();
            if (_dividerSprite != null)
            {
                image.sprite = _dividerSprite;
                image.pixelsPerUnitMultiplier = 1f / _spriteScale;
                image.type = Image.Type.Sliced;
            }
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Окно или плашка: 9-slice из UI-пака, тонируется цветом, поверх — рамка.</summary>
        public static Image Panel(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color color)
        {
            var image = Rect(name, parent, anchor, pivot, position, size).gameObject.AddComponent<Image>();
            ApplySprite(image, _panelSprite);
            image.color = color;
            if (_frameSprite != null) Frame(image.rectTransform);
            return image;
        }

        /// <summary>Затемнение или подложка без рамки: плоский цвет, без спрайта.</summary>
        public static Image Overlay(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color color)
        {
            var image = Rect(name, parent, anchor, pivot, position, size).gameObject.AddComponent<Image>();
            image.color = color; // ловит клики, как и раньше: затемнение закрывает окно под собой
            return image;
        }

        private static void ApplySprite(Image image, Sprite sprite)
        {
            if (sprite == null) return;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f / _spriteScale; // больше масштаб — крупнее орнамент рамки
        }

        private static void Frame(RectTransform parent)
        {
            var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            frame.transform.SetParent(parent, false);
            var rect = frame.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            ApplySprite(frame, _frameSprite);
            frame.color = _frameColor;
            frame.raycastTarget = false;
        }

        public static Button Button(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            Color color, string label, float fontSize)
        {
            var image = Panel(name, parent, anchor, pivot, position, size, color);
            var frame = image.transform.Find("Frame");
            if (frame != null && _frameSprite != null) frame.GetComponent<Image>().color = _buttonFrameColor; // золотая рамка кнопки
            var button = image.gameObject.AddComponent<Button>();
            image.gameObject.AddComponent<Presentation.UiButtonSound>();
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
