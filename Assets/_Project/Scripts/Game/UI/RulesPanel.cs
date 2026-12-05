using Fortuna.Core.Match;
using Fortuna.Game.Config;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>
    /// Экран правил: заголовок, четыре вкладки (Controls, Mechanics, Cards, Story), прокручиваемый текст и кнопка Close.
    /// Только текст и простые кнопки. Содержимое — из RulesText (числа и карты берутся из настроек матча).
    /// Esc закрывает окно.
    /// </summary>
    public sealed class RulesPanel : MonoBehaviour
    {
        private VisualConfig _config;
        private MatchRules _rules;
        private TextMeshProUGUI _text;
        private ScrollRect _scroll;
        private Button[] _tabs;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>Создаёт закрытое окно правил поверх всего, что уже есть в родителе (родитель — холст).</summary>
        public static RulesPanel Create(Transform parent, VisualConfig config, MatchRules rules)
        {
            var back = UiFactory.Overlay("RulesPanel", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.94f));
            var rect = back.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var panel = back.gameObject.AddComponent<RulesPanel>();
            panel._config = config;
            panel._rules = rules;
            panel.Build();
            back.gameObject.SetActive(false);
            return panel;
        }

        public void Open()
        {
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            Select(0);
        }

        public void Close() => gameObject.SetActive(false);

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close();
        }

        private void Build()
        {
            var center = new Vector2(0.5f, 0.5f);
            var title = UiFactory.Text("Title", transform, center, new Vector2(0, 440), new Vector2(1400, 110), 90, TextAlignmentOptions.Center);
            title.text = "RULES";
            title.fontStyle = FontStyles.Bold;
            title.color = new Color(0.85f, 0.12f, 0.1f);

            // Вкладки в ряд над текстом.
            _tabs = new Button[RulesText.TabNames.Length];
            float width = 340f, gap = 20f;
            float x0 = -(RulesText.TabNames.Length - 1) * (width + gap) * 0.5f;
            for (int i = 0; i < _tabs.Length; i++)
            {
                int index = i;
                var button = UiFactory.Button("Tab " + RulesText.TabNames[i], transform, center, center, new Vector2(x0 + i * (width + gap), 335),
                    new Vector2(width, 80), _config.DialogueBoxColor, RulesText.TabNames[i], 40);
                button.GetComponentInChildren<TextMeshProUGUI>().color = _config.DialogueTextColor;
                button.onClick.AddListener(() => Select(index));
                _tabs[i] = button;
            }

            // Табличка с прокручиваемым текстом.
            var plate = UiFactory.Panel("Plate", transform, center, center, new Vector2(0, -65), new Vector2(1560, 650), _config.DialogueBoxColor);
            plate.raycastTarget = false;

            var scrollRect = UiFactory.Rect("Scroll", plate.transform, center, center, Vector2.zero, Vector2.zero);
            scrollRect.anchorMin = Vector2.zero;
            scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(30, 28);
            scrollRect.offsetMax = new Vector2(-30, -28);
            var hit = scrollRect.gameObject.AddComponent<Image>(); // принимает колесо мыши
            hit.color = new Color(0f, 0f, 0f, 0f);

            var viewport = UiFactory.Rect("Viewport", scrollRect, center, center, Vector2.zero, Vector2.zero);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = viewport.offsetMax = Vector2.zero;
            viewport.gameObject.AddComponent<RectMask2D>();

            _text = UiFactory.Text("Content", viewport, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-30, 0), 30, TextAlignmentOptions.TopLeft);
            var contentRect = _text.rectTransform;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(-30, 0);
            _text.color = _config.DialogueTextColor;
            _text.outlineWidth = 0f;
            _text.richText = true;
            _text.enableAutoSizing = false;
            _text.fontSize = 30;
            _text.textWrappingMode = TextWrappingModes.Normal;
            _text.raycastTarget = false;
            var fitter = _text.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            _scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 45f;
            _scroll.viewport = viewport;
            _scroll.content = contentRect;

            var close = UiFactory.Button("Close", transform, center, center, new Vector2(0, -460), new Vector2(420, 90), _config.DialogueBoxColor, "Close", 44);
            close.GetComponentInChildren<TextMeshProUGUI>().color = _config.DialogueTextColor;
            close.onClick.AddListener(Close);
        }

        private void Select(int index)
        {
            _text.text = RulesText.For(index, _rules);
            for (int i = 0; i < _tabs.Length; i++)
            {
                var image = _tabs[i].targetGraphic;
                if (image != null) image.color = i == index ? Color.Lerp(_config.DialogueBoxColor, Color.white, 0.3f) : _config.DialogueBoxColor;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(_text.rectTransform);
            _scroll.verticalNormalizedPosition = 1f;
        }
    }
}
