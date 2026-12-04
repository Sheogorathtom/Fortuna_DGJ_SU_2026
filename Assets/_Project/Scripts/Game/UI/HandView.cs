using System;
using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Core.Cards;
using Fortuna.Core.Events;
using Fortuna.Game.Config;
using Fortuna.Game.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>
    /// Рука одной стороны внизу экрана. Состав руки меняется только по событиям (CardDrawn/Played/Replaced),
    /// поэтому карты появляются синхронно с анимациями. Доступность и выбор задаёт контроллер ввода через Refresh.
    /// </summary>
    public sealed class HandView : MonoBehaviour, IPresenterModule
    {
        private sealed class CardSlot
        {
            public CardInstanceId Id;
            public CardDefinition Definition;
            public RectTransform Root;
            public Button Button;
            public Image Background;
            public Outline Outline;
        }

        private static readonly Vector2 CardSize = new Vector2(170, 230);
        private const float Spacing = 14f;
        private const float SelectedLift = 28f;

        private readonly List<CardSlot> _slots = new List<CardSlot>();
        private VisualConfig _config;
        private GameRules _rules;
        private PlayerId _side;
        private RectTransform _row;

        /// <summary>Клик по карте (передаётся контроллеру ввода).</summary>
        public event Action<CardInstanceId> CardClicked;

        public static HandView Create(Transform canvas, VisualConfig config, GameRules rules, PlayerId side)
        {
            var row = UiFactory.Rect($"Hand {side}", canvas, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 24), new Vector2(1200, CardSize.y));
            var view = row.gameObject.AddComponent<HandView>();
            view._config = config;
            view._rules = rules;
            view._side = side;
            view._row = row;
            return view;
        }

        public void Install(EventPlayer player)
        {
            player.On<CardDrawn>(e => { if (e.Player == _side) Add(e.CardId, e.DefinitionId, _slots.Count); });
            player.On<CardPlayed>(e => { if (e.Player == _side) Remove(e.CardId); });
            player.On<CardReplaced>(e =>
            {
                if (e.Player != _side) return;
                Remove(e.ReturnedCardId);
                Add(e.DrawnCardId, e.DrawnDefinitionId, e.HandIndex);
            });
        }

        /// <param name="isPlayable">Можно ли сыграть карту сейчас (хватает маны).</param>
        /// <param name="interactable">Можно ли вообще кликать (свой ход, анимации закончились).</param>
        /// <param name="dimAll">Затемнить всю руку (партия окончена).</param>
        public void Refresh(Func<CardInstanceId, bool> isPlayable, CardInstanceId selected, bool interactable, bool dimAll = false)
        {
            foreach (var slot in _slots)
            {
                bool playable = isPlayable(slot.Id);
                bool isSelected = slot.Id == selected;
                slot.Button.interactable = interactable;
                bool dim = dimAll || (interactable && !playable);
                var color = CardColor(slot.Definition) * (dim ? 0.55f : 1f);
                color.a = 1f;
                slot.Background.color = color;
                slot.Outline.enabled = isSelected;
            }
            Layout(selected);
        }

        private void Add(CardInstanceId id, string definitionId, int index)
        {
            if (!_rules.Cards.TryGet(definitionId, out var definition)) return;

            var root = UiFactory.Rect($"Card {definition.Id}{id}", _row, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, CardSize);
            var background = root.gameObject.AddComponent<Image>();
            background.color = CardColor(definition);
            var outline = root.gameObject.AddComponent<Outline>();
            outline.effectColor = _config.CardSelectedColor;
            outline.effectDistance = new Vector2(5, -5);
            outline.enabled = false;
            var button = root.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() => CardClicked?.Invoke(id));

            var cost = UiFactory.Panel("Cost", root, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(18, -18), new Vector2(54, 54), _config.ManaColor);
            cost.raycastTarget = false;
            var costText = UiFactory.FillText("Value", cost.transform, 34, TextAlignmentOptions.Center, 0f);
            costText.text = definition.ManaCost.ToString();
            costText.fontStyle = FontStyles.Bold;

            var title = UiFactory.Text("Name", root, new Vector2(0.5f, 1f), new Vector2(0, -62), new Vector2(160, 40), 28, TextAlignmentOptions.Center);
            title.text = definition.DisplayName;
            title.fontStyle = FontStyles.Bold;

            var description = UiFactory.Text("Description", root, new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(156, 90), 20, TextAlignmentOptions.Center);
            description.text = CardText.Describe(definition);
            description.color = new Color(1f, 1f, 1f, 0.9f);

            var stats = UiFactory.Text("Stats", root, new Vector2(0.5f, 0f), new Vector2(0, 26), new Vector2(160, 36), 24, TextAlignmentOptions.Center);
            stats.text = CardText.Stats(definition);
            stats.color = _config.AttackBadgeColor;

            var slot = new CardSlot { Id = id, Definition = definition, Root = root, Button = button, Background = background, Outline = outline };
            _slots.Insert(Mathf.Clamp(index, 0, _slots.Count), slot);
            Layout(CardInstanceId.None);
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

        private Color CardColor(CardDefinition definition)
        {
            var color = definition.Kind == CardKind.Unit ? _config.CardUnitColor : _config.CardSpellColor;
            return new Color(color.r, color.g, color.b, 1f);
        }
    }
}
