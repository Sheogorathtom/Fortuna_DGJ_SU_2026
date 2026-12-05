using System;
using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Core.Match;
using Fortuna.Game.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>Выбор перка проигравшим раунд (FIXES_v2 §7.3): 3 кнопки, для «Инициативы» — второй вопрос «кто первый».</summary>
    public sealed class PerkPanel : MonoBehaviour
    {
        private VisualConfig _config;
        private TextMeshProUGUI _title;
        private readonly List<GameObject> _dynamic = new List<GameObject>();

        public static PerkPanel Create(Transform canvas, VisualConfig config)
        {
            var overlay = UiFactory.Overlay("PerkChoice", canvas, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.6f));
            var rect = overlay.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var panel = overlay.gameObject.AddComponent<PerkPanel>();
            panel._config = config;
            var center = new Vector2(0.5f, 0.5f);
            var paper = UiFactory.Panel("Paper", panel.transform, center, center, new Vector2(0, 0), new Vector2(1500, 560), config.PaperColor);
            paper.raycastTarget = false;
            panel._title = UiFactory.Text("Title", panel.transform, center, new Vector2(0, 200), new Vector2(1400, 90), 56, TextAlignmentOptions.Center);
            panel._title.color = config.PaperInkColor;
            panel._title.outlineWidth = 0f;
            overlay.gameObject.SetActive(false);
            return panel;
        }

        public static string NameOf(PerkId perk)
        {
            switch (perk)
            {
                case PerkId.Treasury: return "Treasury";
                case PerkId.Rush: return "Rush";
                case PerkId.Fortress: return "Fortress";
                case PerkId.Scouting: return "Scouting";
                case PerkId.Initiative: return "Initiative";
                default: return "Knack";
            }
        }

        public static string DescriptionOf(PerkId perk, ExperimentalRules ex)
        {
            switch (perk)
            {
                case PerkId.Treasury: return $"+{ex.TreasuryCoins} coins at auction";
                case PerkId.Rush: return $"+{ex.RushMana} starting mana";
                case PerkId.Fortress: return $"General +{ex.FortressHp} HP";
                case PerkId.Scouting: return "See secret lots";
                case PerkId.Initiative: return "You choose who moves first";
                default: return $"First ability is cheaper by {ex.KnackDiscount}";
            }
        }

        public void ShowPerks(IReadOnlyList<PerkId> options, ExperimentalRules ex, Action<PerkId> chosen)
        {
            Clear();
            Open();
            _title.text = "You lost the round — pick a perk";
            float width = 440f, gap = 30f;
            float x0 = -(options.Count - 1) * (width + gap) / 2f;
            for (int i = 0; i < options.Count; i++)
            {
                var perk = options[i];
                AddButton(NameOf(perk) + "\n<size=60%>" + DescriptionOf(perk, ex) + "</size>", new Vector2(x0 + i * (width + gap), -20), new Vector2(width, 260), () => chosen(perk));
            }
        }

        public void ShowFirstPlayer(string meName, string foeName, Action<bool> meFirst)
        {
            Clear();
            Open();
            _title.text = "Initiative: who moves first?";
            AddButton(meName, new Vector2(-250, -20), new Vector2(440, 200), () => meFirst(true));
            AddButton(foeName, new Vector2(250, -20), new Vector2(440, 200), () => meFirst(false));
        }

        public void Close() { Clear(); gameObject.SetActive(false); }

        private void AddButton(string text, Vector2 pos, Vector2 size, Action click)
        {
            var center = new Vector2(0.5f, 0.5f);
            var button = UiFactory.Button("Option", transform, center, center, pos, size, _config.EndTurnColor, text, 44);
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.color = _config.PaperInkColor;
            label.outlineWidth = 0f;
            button.onClick.AddListener(() => click());
            _dynamic.Add(button.gameObject);
        }

        private void Open() { transform.SetAsLastSibling(); gameObject.SetActive(true); }

        private void Clear()
        {
            foreach (var go in _dynamic) if (go != null) Destroy(go);
            _dynamic.Clear();
        }
    }
}
