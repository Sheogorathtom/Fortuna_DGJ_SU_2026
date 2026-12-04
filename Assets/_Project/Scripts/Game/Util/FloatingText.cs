using TMPro;
using UnityEngine;

namespace Fortuna.Game.Util
{
    /// <summary>Всплывающее число урона/лечения: поднимается и тает. Живёт само, не блокирует очередь событий.</summary>
    public sealed class FloatingText : MonoBehaviour
    {
        private TextMeshPro _text;
        private float _duration;
        private float _age;
        private Vector3 _start;

        public static void Spawn(string text, Color color, Vector3 worldPosition, float duration, float scale = 1f)
        {
            var go = new GameObject($"FloatingText {text}");
            go.transform.position = worldPosition;
            var floating = go.AddComponent<FloatingText>();
            floating._duration = Mathf.Max(0.1f, duration);
            floating._start = worldPosition;

            floating._text = go.AddComponent<TextMeshPro>();
            floating._text.text = text;
            floating._text.color = color;
            floating._text.fontSize = 4f * scale;
            floating._text.fontStyle = FontStyles.Bold;
            floating._text.textWrappingMode = TextWrappingModes.NoWrap;
            floating._text.overflowMode = TextOverflowModes.Overflow;
            floating._text.alignment = TextAlignmentOptions.Center;
            floating._text.outlineWidth = 0.25f;
            floating._text.outlineColor = Color.black;
            floating._text.rectTransform.sizeDelta = new Vector2(2f * scale, 1f * scale);
        }

        private void LateUpdate()
        {
            _age += Time.deltaTime;
            float k = _age / _duration;
            transform.position = _start + Vector3.up * (0.6f * k);

            var camera = Camera.main;
            if (camera != null) transform.rotation = camera.transform.rotation;

            var color = _text.color;
            color.a = 1f - Mathf.Clamp01((k - 0.5f) * 2f);
            _text.color = color;

            if (_age >= _duration) Destroy(gameObject);
        }
    }
}
