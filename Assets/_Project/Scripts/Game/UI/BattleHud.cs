using System.Collections;
using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Game.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>
    /// Прототипный HUD этапа 4: генералы, мана, рука/колода, баннер хода и лог действий.
    /// Собирается из кода, чтобы не зависеть от префабов; на этапе 5 рука и кнопки станут отдельными вьюхами.
    /// </summary>
    public sealed class BattleHud : MonoBehaviour
    {
        private sealed class SidePanel
        {
            public TextMeshProUGUI Title;
            public TextMeshProUGUI Hp;
            public TextMeshProUGUI Mana;
            public TextMeshProUGUI Cards;
            public int HandCount;
            public int DeckCount;
        }

        private readonly Dictionary<PlayerId, SidePanel> _panels = new Dictionary<PlayerId, SidePanel>();
        private readonly Queue<string> _logLines = new Queue<string>();
        private VisualConfig _config;
        private TextMeshProUGUI _banner;
        private TextMeshProUGUI _log;
        private TextMeshProUGUI _help;

        public static BattleHud Create(VisualConfig config, GameRules rules, string helpText)
        {
            var root = new GameObject("BattleHud");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            var hud = root.AddComponent<BattleHud>();
            hud.Build(config, rules, helpText);
            return hud;
        }

        private void Build(VisualConfig config, GameRules rules, string helpText)
        {
            _config = config;
            int deckSize = 0;
            foreach (var entry in rules.DeckList) deckSize += entry.Count;

            _panels[PlayerId.Left] = CreatePanel(PlayerId.Left, new Vector2(0, 1), new Vector2(40, -30), TextAlignmentOptions.TopLeft, deckSize);
            _panels[PlayerId.Right] = CreatePanel(PlayerId.Right, new Vector2(1, 1), new Vector2(-40, -30), TextAlignmentOptions.TopRight, deckSize);

            _banner = CreateText("Banner", new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1400, 120), 64, TextAlignmentOptions.Center);
            _banner.fontStyle = FontStyles.Bold;
            _banner.alpha = 0f;

            // Низ экрана занят рукой и кнопками — лог слева над рукой, подсказка по управлению сверху.
            _log = CreateText("Log", new Vector2(0, 0), new Vector2(40, 330), new Vector2(560, 260), 22, TextAlignmentOptions.BottomLeft);
            _log.rectTransform.pivot = new Vector2(0, 0);
            _log.color = new Color(1f, 1f, 1f, 0.75f);

            _help = CreateText("Help", new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(1300, 40), 22, TextAlignmentOptions.Top);
            _help.rectTransform.pivot = new Vector2(0.5f, 1);
            _help.color = new Color(1f, 1f, 1f, 0.6f);
            _help.text = helpText;
        }

        private SidePanel CreatePanel(PlayerId side, Vector2 anchor, Vector2 offset, TextAlignmentOptions alignment, int deckSize)
        {
            var color = _config.SideColor(side);
            var panel = new SidePanel { DeckCount = deckSize };
            float y = offset.y;

            panel.Title = CreateText($"{side} Title", anchor, new Vector2(offset.x, y), new Vector2(500, 50), 36, alignment);
            panel.Title.text = _config.SideName(side).ToUpperInvariant();
            panel.Title.color = color;
            panel.Title.fontStyle = FontStyles.Bold;

            panel.Hp = CreateText($"{side} Hp", anchor, new Vector2(offset.x, y - 50), new Vector2(500, 70), 56, alignment);
            panel.Hp.color = _config.HpBadgeColor;
            panel.Hp.fontStyle = FontStyles.Bold;

            panel.Mana = CreateText($"{side} Mana", anchor, new Vector2(offset.x, y - 125), new Vector2(500, 40), 30, alignment);
            panel.Mana.color = new Color(0.45f, 0.8f, 1f);

            panel.Cards = CreateText($"{side} Cards", anchor, new Vector2(offset.x, y - 165), new Vector2(500, 40), 26, alignment);
            panel.Cards.color = new Color(1f, 1f, 1f, 0.75f);

            foreach (var text in new[] { panel.Title, panel.Hp, panel.Mana, panel.Cards })
                text.rectTransform.pivot = anchor;

            RefreshCards(panel);
            _panels[side] = panel;
            SetMana(side, 0, 0);
            return panel;
        }

        private TextMeshProUGUI CreateText(string objectName, Vector2 anchor, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(0, 0, 0, 200);
            return text;
        }

        // ---------- API для презентеров ----------

        public void SetGeneralHp(PlayerId side, int hp) => _panels[side].Hp.text = $"♥ {hp}";

        public void SetMana(PlayerId side, int mana, int maxMana)
        {
            var filled = new string('●', Mathf.Max(0, mana));
            var empty = new string('○', Mathf.Max(0, maxMana - mana));
            _panels[side].Mana.text = $"Мана {mana}/{maxMana}  {filled}{empty}";
        }

        public void ChangeCards(PlayerId side, int handDelta, int deckDelta)
        {
            var panel = _panels[side];
            panel.HandCount += handDelta;
            panel.DeckCount += deckDelta;
            RefreshCards(panel);
        }

        private static void RefreshCards(SidePanel panel) =>
            panel.Cards.text = $"Рука {panel.HandCount}   Колода {panel.DeckCount}";

        public void SetActiveSide(PlayerId side)
        {
            foreach (var pair in _panels)
                pair.Value.Title.text = (pair.Key == side ? "» " : "") + _config.SideName(pair.Key).ToUpperInvariant();
        }

        public void Log(string line)
        {
            _logLines.Enqueue(line);
            while (_logLines.Count > 8) _logLines.Dequeue();
            _log.text = string.Join("\n", _logLines);
        }

        public IEnumerator ShowBanner(string text, Color color, float seconds)
        {
            _banner.text = text;
            _banner.color = color;
            const float fade = 0.15f;
            for (float t = 0f; t < fade; t += Time.deltaTime) { _banner.alpha = t / fade; yield return null; }
            _banner.alpha = 1f;
            yield return new WaitForSeconds(Mathf.Max(0f, seconds - 2 * fade));
            for (float t = 0f; t < fade; t += Time.deltaTime) { _banner.alpha = 1f - t / fade; yield return null; }
            _banner.alpha = 0f;
        }

        public void ShowPersistentBanner(string text, Color color)
        {
            _banner.text = text;
            _banner.color = color;
            _banner.alpha = 1f;
        }
    }
}
