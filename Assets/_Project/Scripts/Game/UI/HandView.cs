using System;
using System.Collections.Generic;
using System.Linq;
using Fortuna.Core;
using Fortuna.Core.Cards;
using Fortuna.Core.Effects;
using Fortuna.Core.Events;
using Fortuna.Game.Config;
using Fortuna.Game.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>
    /// Рука одной стороны: карты «на старой бумаге», как на аукционе. Состав меняется только по событиям
    /// (CardDealt/CardPlayed), поэтому карты появляются синхронно с анимациями.
    /// Рука игрока — внизу и кликабельна; рука соперника — сверху, только для просмотра (GDD §3: карты соперника видны).
    /// </summary>
    public sealed class HandView : MonoBehaviour, IPresenterModule
    {
        private sealed class CardSlot
        {
            public CardInstanceId Id;
            public CardData Definition;
            public RectTransform Root;
            public Button Button;
            public Image Background;
            public Outline Outline;
        }

        private static readonly Vector2 CardSize = new Vector2(170, 236);
        private const float Spacing = 14f;
        private const float SelectedLift = 28f;

        private readonly List<CardSlot> _slots = new List<CardSlot>();
        private VisualConfig _config;
        private GameRules _rules;
        private PlayerId _side;
        private bool _interactive;
        private RectTransform _row;

        /// <summary>Клик по карте (передаётся контроллеру ввода).</summary>
        public event Action<CardInstanceId> CardClicked;

        /// <summary>Рука игрока: внизу экрана, карты кликабельны.</summary>
        public static HandView Create(Transform canvas, VisualConfig config, GameRules rules, PlayerId side) =>
            Create(canvas, config, rules, side, top: false, scale: 1f, interactive: true);

        /// <summary>Открытая рука соперника: сверху, уменьшенная, без кликов.</summary>
        public static HandView CreateOpponent(Transform canvas, VisualConfig config, GameRules rules, PlayerId side, float scale = 0.6f) =>
            Create(canvas, config, rules, side, top: true, scale: scale, interactive: false);

        private static HandView Create(Transform canvas, VisualConfig config, GameRules rules, PlayerId side, bool top, float scale, bool interactive)
        {
            var anchor = new Vector2(0.5f, top ? 1f : 0f);
            var row = UiFactory.Rect($"Hand {side}", canvas, anchor, anchor, new Vector2(0, top ? -14 : 24), new Vector2(1200, CardSize.y));
            row.localScale = Vector3.one * scale;
            var view = row.gameObject.AddComponent<HandView>();
            view._config = config;
            view._rules = rules;
            view._side = side;
            view._interactive = interactive;
            view._row = row;
            return view;
        }

        public void Install(EventPlayer player)
        {
            player.On<CardDealt>(e => { if (e.Player == _side) Add(e.CardId, e.DefinitionId, _slots.Count); });
            player.On<CardPlayed>(e => { if (e.Player == _side) Remove(e.CardId); });
        }

        /// <param name="isPlayable">Можно ли сыграть карту сейчас (хватает маны).</param>
        /// <param name="interactable">Можно ли вообще кликать (свой ход, анимации закончились).</param>
        /// <param name="dimAll">Затемнить всю руку (партия окончена).</param>
        public void Refresh(Func<CardInstanceId, bool> isPlayable, CardInstanceId selected, bool interactable, bool dimAll = false)
        {
            foreach (var slot in _slots)
            {
                bool dim = dimAll || (interactable && !isPlayable(slot.Id));
                slot.Background.color = Paper(dim);
                if (slot.Button != null) slot.Button.interactable = interactable;
                slot.Outline.enabled = slot.Id == selected;
            }
            Layout(selected);
        }

        private void Add(CardInstanceId id, string definitionId, int index)
        {
            if (!_rules.Cards.TryGet(definitionId, out var definition)) return;
            var ink = _config.PaperInkColor;

            var root = UiFactory.Rect($"Card {definition.Id}{id}", _row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, CardSize);
            var frame = root.gameObject.AddComponent<Image>();
            frame.color = Color.Lerp(ink, _config.PaperColor, 0.4f);
            var background = UiFactory.Panel("Paper", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, CardSize - new Vector2(10, 10), Paper(false));
            background.raycastTarget = false;

            var outline = root.gameObject.AddComponent<Outline>();
            outline.effectColor = _config.CardSelectedColor;
            outline.effectDistance = new Vector2(6, -6);
            outline.enabled = false;

            Button button = null;
            if (_interactive)
            {
                button = root.gameObject.AddComponent<Button>();
                button.targetGraphic = frame;
                button.onClick.AddListener(() => CardClicked?.Invoke(id));
            }

            var cost = UiFactory.Panel("Cost", root, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(24, -24), new Vector2(48, 48), _config.CostBadgeColor);
            cost.raycastTarget = false;
            var costText = UiFactory.FillText("Value", cost.transform, 32, TextAlignmentOptions.Center, 0f);
            costText.text = definition.ManaCost.ToString();
            costText.fontStyle = FontStyles.Bold;
            costText.outlineWidth = 0f;

            var title = InkText(root, "Name", definition.DisplayName, new Vector2(0.5f, 1f), new Vector2(20, -26), new Vector2(116, 40), 24, true);
            title.fontSizeMin = 13;

            if (definition.Kind == CardKind.Unit)
            {
                var kind = UiFactory.Panel("UnitStripe", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(150, 60), WithAlpha(_config.SideColor(_side), 0.35f));
                kind.raycastTarget = false;
                InkText(kind.transform, "Kind", "Юнит", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140, 50), 26, true);
            }
            else
            {
                AreaDiagram(root, definition);
            }

            InkText(root, "Description", CardText.Describe(definition), new Vector2(0.5f, 0.5f), new Vector2(0, -44), new Vector2(156, 70), 18, false);
            InkText(root, "Stats", definition.Kind == CardKind.Unit ? $"АТК {definition.UnitStats.Attack}  |  HP {definition.UnitStats.MaxHp}" : "Способность",
                new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(156, 30), 20, true);

            var slot = new CardSlot { Id = id, Definition = definition, Root = root, Button = button, Background = background, Outline = outline };
            _slots.Insert(Mathf.Clamp(index, 0, _slots.Count), slot);
            Layout(CardInstanceId.None);
        }

        /// <summary>Схема области способности на поле 5×5 — та же, что на карте аукциона.</summary>
        private void AreaDiagram(RectTransform root, CardData card)
        {
            if (card.Area == null) return;
            const int n = 5;
            const float cell = 13f;
            var board = new Fortuna.Core.Board(n, n);
            var cells = card.Area.GetCells(board, new GridPos(n / 2, n / 2), 0).ToList();
            var hit = AreaColor(card);
            var empty = Color.Lerp(_config.PaperColor, _config.PaperInkColor, 0.25f);
            foreach (var pos in board.AllCells())
            {
                var position = new Vector2((pos.Col - (n - 1) * 0.5f) * cell, 30 + (pos.Row - (n - 1) * 0.5f) * cell);
                var image = UiFactory.Panel($"Cell {pos.Col},{pos.Row}", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, Vector2.one * (cell - 2f),
                    cells.Contains(pos) ? hit : empty);
                image.raycastTarget = false;
            }
        }

        private Color AreaColor(CardData card)
        {
            switch (card.Effects.FirstOrDefault())
            {
                case DamageEffect _: return WithAlpha(_config.DamageTextColor * 0.85f, 1f);
                case HealEffect _: return WithAlpha(_config.HealTextColor * 0.7f, 1f);
                case StunEffect _: return WithAlpha(_config.StunColor * 0.85f, 1f);
                case AttackBuffEffect _: return WithAlpha(_config.AttackBadgeColor * 0.85f, 1f);
                default: return WithAlpha(_config.HighlightArea, 1f);
            }
        }

        private TextMeshProUGUI InkText(Transform parent, string name, string value, Vector2 anchor, Vector2 position, Vector2 size, float fontSize, bool bold)
        {
            var text = UiFactory.Text(name, parent, anchor, position, size, fontSize, TextAlignmentOptions.Center);
            text.text = value;
            text.color = _config.PaperInkColor;
            text.outlineWidth = 0f;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.enableAutoSizing = true;
            text.fontSizeMin = 11;
            text.fontSizeMax = fontSize;
            return text;
        }

        private void Remove(CardInstanceId id)
        {
            var slot = _slots.Find(s => s.Id == id);
            if (slot == null) return;
            _slots.Remove(slot);
            Destroy(slot.Root.gameObject);
            Layout(CardInstanceId.None);
        }

        private void Layout(CardInstanceId selected)
        {
            float step = CardSize.x + Spacing;
            float start = -(_slots.Count - 1) * step * 0.5f;
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                slot.Root.anchoredPosition = new Vector2(start + i * step, slot.Id == selected ? SelectedLift : 0f);
                slot.Root.SetSiblingIndex(i);
            }
        }

        private Color Paper(bool dim) => WithAlpha(dim ? Color.Lerp(_config.PaperColor, Color.black, 0.45f) : _config.PaperColor, 1f);

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
