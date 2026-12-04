using System.Collections.Generic;
using Fortuna.Core.Interaction;
using Fortuna.Game.Board;
using Fortuna.Game.Config;
using TMPro;
using UnityEngine;

namespace Fortuna.Game.UI
{
    /// <summary>Предпросмотр урона (FIXES_v2 §7.1): над юнитами «−2 · смерть», «+2», «−4 (контратака)». Только показ.</summary>
    public sealed class PreviewOverlay : MonoBehaviour
    {
        private readonly List<TextMeshProUGUI> _labels = new List<TextMeshProUGUI>();
        private RectTransform _canvasRect;
        private VisualConfig _config;

        public static PreviewOverlay Create(Transform canvas, VisualConfig config)
        {
            var go = new GameObject("Preview Overlay", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero; // на весь холст: подписи считаются от его левого нижнего угла
            var overlay = go.AddComponent<PreviewOverlay>();
            overlay._canvasRect = canvas as RectTransform;
            overlay._config = config;
            return overlay;
        }

        public void Show(ActionPreview preview, BoardView board, Camera camera)
        {
            int used = 0;
            foreach (var outcome in preview.Outcomes)
            {
                if (outcome.Damage == 0 && outcome.Heal == 0) continue;
                var label = Label(used++);
                label.text = Describe(outcome);
                label.color = outcome.Heal > 0 && outcome.Damage == 0 ? _config.HealTextColor
                    : outcome.IsCounter ? new Color(1f, 0.6f, 0.2f) : _config.DamageTextColor;
                var screen = camera.WorldToScreenPoint(board.GridToWorld(outcome.Position) + Vector3.up * (outcome.IsCounter ? 0.1f : 1.1f));
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out var local))
                    label.rectTransform.anchoredPosition = local + _canvasRect.rect.size * 0.5f;
                label.gameObject.SetActive(true);
            }
            for (int i = used; i < _labels.Count; i++) _labels[i].gameObject.SetActive(false);
        }

        public void Hide()
        {
            foreach (var label in _labels) label.gameObject.SetActive(false);
        }

        private static string Describe(UnitOutcome o)
        {
            var parts = new List<string>();
            if (o.Damage > 0) parts.Add($"−{o.Damage}");
            if (o.Heal > 0) parts.Add($"+{o.Heal}");
            var text = string.Join(" ", parts);
            if (o.Dies) text += " · смерть";
            else if (o.IsCounter) text += " (контратака)";
            return text;
        }

        private TextMeshProUGUI Label(int index)
        {
            while (_labels.Count <= index)
            {
                var text = UiFactory.Text($"Label {_labels.Count}", transform, Vector2.zero, Vector2.zero, new Vector2(420, 50), 32, TextAlignmentOptions.Center);
                text.rectTransform.anchorMin = text.rectTransform.anchorMax = Vector2.zero;
                text.fontStyle = FontStyles.Bold;
                text.raycastTarget = false;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Overflow;
                text.outlineWidth = 0.3f;
                text.outlineColor = new Color32(0, 0, 0, 230);
                _labels.Add(text);
            }
            return _labels[index];
        }
    }
}
