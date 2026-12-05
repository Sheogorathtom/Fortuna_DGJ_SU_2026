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
        }

        private readonly Dictionary<PlayerId, SidePanel> _panels = new Dictionary<PlayerId, SidePanel>();
        private readonly Queue<string> _logLines = new Queue<string>();
        private VisualConfig _config;
        private TextMeshProUGUI _banner;
        private TextMeshProUGUI _log;
        private TextMeshProUGUI _help;
        private TextMeshProUGUI _round;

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
            _panels[PlayerId.Left] = CreatePanel(PlayerId.Left, new Vector2(0, 1), new Vector2(28, -18), TextAlignmentOptions.TopLeft);
            _panels[PlayerId.Right] = CreatePanel(PlayerId.Right, new Vector2(1, 1), new Vector2(-28, -18), TextAlignmentOptions.TopRight);

            _banner = CreateText("Banner", new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1400, 120), 64, TextAlignmentOptions.Center);
            _banner.fontStyle = FontStyles.Bold;
            _banner.alpha = 0f;

            // Низ экрана занят рукой и кнопками — лог слева над рукой, подсказка по управлению сверху.
            _log = CreateText("Log", new Vector2(0, 0), new Vector2(40, 330), new Vector2(560, 260), 22, TextAlignmentOptions.BottomLeft);
            _log.rectTransform.pivot = new Vector2(0, 0);
            _log.color = new Color(1f, 1f, 1f, 0.75f);

            // Сверху по центру — открытая рука соперника, поэтому подсказка по управлению под плашкой бота.
            _help = CreateText("Help", new Vector2(1, 1), new Vector2(-28, -250), new Vector2(330, 160), 20, TextAlignmentOptions.TopRight);
            _help.rectTransform.pivot = new Vector2(1, 1);
            _help.color = new Color(1f, 1f, 1f, 0.6f);
            _help.text = helpText;
        }

        /// <summary>Плашка стороны «на бумаге», как на аукционе: имя, HP генерала, мана, карты в руке.</summary>
        private SidePanel CreatePanel(PlayerId side, Vector2 anchor, Vector2 offset, TextAlignmentOptions alignment)
        {
            var color = _config.SideColor(side);
            var plate = UiFactory.Panel($"{side} Plate", transform, anchor, anchor, offset, new Vector2(330, 214), _config.PaperColor);
            plate.raycastTarget = false;
            var stripe = UiFactory.Divider("Stripe", plate.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(330, 16), color);
            stripe.raycastTarget = false;

            var panel = new SidePanel
            {
                Title = PlateText(plate.transform, "Title", 66, 44, true),
                Hp = PlateText(plate.transform, "Hp", 16, 44, true),
                Mana = PlateText(plate.transform, "Mana", -34, 28, false),
                Cards = PlateText(plate.transform, "Cards", -74, 26, false),
            };
            panel.Title.text = _config.SideName(side).ToUpperInvariant();
            panel.Title.color = Color.Lerp(_config.PaperInkColor, color, 0.75f); // You — синий, Devil — красный
            panel.Hp.color = new Color(0.55f, 0.1f, 0.06f);
            panel.Mana.color = new Color(0.12f, 0.25f, 0.5f);

            RefreshCards(panel);
            _panels[side] = panel;
            SetMana(side, 0, 0);
            return panel;
        }

        private TextMeshProUGUI PlateText(Transform plate, string name, float y, float fontSize, bool bold)
        {
            var text = UiFactory.Text(name, plate, new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(300, fontSize + 8), fontSize, TextAlignmentOptions.Center);
            text.color = _config.PaperInkColor;
            text.outlineWidth = 0f;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.enableAutoSizing = true;
            text.fontSizeMin = 14;
            text.fontSizeMax = fontSize;
            return text;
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

        /// <summary>Номер раунда и счёт матча (слева внизу).</summary>
        public void SetRoundInfo(string text)
        {
            if (_round == null)
            {
                // Ширина как у кнопки Speed (300), текст по центру плашки с отступами.
                var plate = UiFactory.Panel("Round", transform, Vector2.zero, Vector2.zero, new Vector2(28, 24), new Vector2(300, 90), _config.PaperColor);
                plate.raycastTarget = false;
                _round = UiFactory.FillText("Text", plate.transform, 22, TextAlignmentOptions.Center, 14f);
                _round.color = _config.PaperInkColor;
                _round.outlineWidth = 0f;
                _round.enableAutoSizing = true;
                _round.fontSizeMin = 12;
                _round.fontSizeMax = 22;
            }
            _round.text = text;
        }

        public void SetGeneralHp(PlayerId side, int hp) => _panels[side].Hp.text = $"{hp} HP";

        public void SetMana(PlayerId side, int mana, int maxMana)
        {
            _panels[side].Mana.text = $"Mana  <b>{mana}</b> / {maxMana}";
        }

        public void ChangeCards(PlayerId side, int handDelta)
        {
            var panel = _panels[side];
            panel.HandCount += handDelta;
            RefreshCards(panel);
        }

        private static void RefreshCards(SidePanel panel) =>
            panel.Cards.text = $"Cards in hand:  {panel.HandCount}";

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
