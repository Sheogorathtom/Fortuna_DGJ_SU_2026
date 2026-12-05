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
            public Graphic Background;
            public Outline Outline;
            public CardFace Face;
        }

        private static readonly Vector2 CardSize = CardFace.Size;
        private const float Spacing = 14f;
        private const float SelectedLift = 28f;
        private const float ZoomScale = 1.7f;

        private readonly List<CardSlot> _slots = new List<CardSlot>();
        private VisualConfig _config;
        private GameRules _rules;
        private PlayerId _side;
        private bool _interactive;
        private bool _top;
        private bool _zoom;
        private CardSlot _hovered;
        private CardPopup _popup;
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
            view._top = top;
            view._zoom = rules.Experimental.CardZoom;
            view._row = row;
            view._popup = view._interactive ? CardPopup.Create(canvas, config) : null;
            return view;
        }

        public void Install(EventPlayer player)
        {
            player.On<CardDealt>(e => { if (e.Player == _side) Add(e.CardId, e.DefinitionId, _slots.Count); });
            // Первым: карта уходит из руки до показа крупным планом (§2.3), а не после него.
            player.On<CardPlayed>(e => { if (e.Player == _side) Remove(e.CardId); }, first: true);
        }

        /// <param name="isPlayable">Можно ли сыграть карту сейчас (хватает маны).</param>
        /// <param name="interactable">Можно ли вообще кликать (свой ход, анимации закончились).</param>
        /// <param name="dimAll">Затемнить всю руку (партия окончена).</param>
        public void Refresh(Func<CardInstanceId, bool> isPlayable, CardInstanceId selected, bool interactable, bool dimAll = false, Func<CardInstanceId, int> costOf = null)
        {
            foreach (var slot in _slots)
            {
                if (costOf != null) slot.Face.SetCost(costOf(slot.Id), slot.Definition.ManaCost);
                bool dim = dimAll || (interactable && !isPlayable(slot.Id));
                slot.Background.color = slot.Face.HasArt ? ArtTint(dim) : Paper(dim);
                if (slot.Button != null) slot.Button.interactable = interactable;
                slot.Outline.enabled = slot.Id == selected;
            }
            Layout(selected);
        }

        private CardInstanceId _lastSelected;

        private void Add(CardInstanceId id, string definitionId, int index)
        {
            if (!_rules.Cards.TryGet(definitionId, out var definition)) return;
            var face = CardFace.Build(_row, $"Card {definition.Id}{id}", definition, _config, _side);
            var root = face.Root;
            var frame = face.Frame;
            var background = face.Background;
            background.color = face.HasArt ? ArtTint(false) : Paper(false);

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
                root.gameObject.AddComponent<Presentation.UiButtonSound>().PlayClick = false; // наведение звучит, клик — CardPick
            }

            var slot = new CardSlot { Id = id, Definition = definition, Root = root, Button = button, Background = background, Outline = outline, Face = face };
            // Наведение нужно и для всплывающего окна юнита; увеличение карты — только при включённом CardZoom.
            var hover = root.gameObject.AddComponent<CardHover>();
            hover.Entered = () =>
            {
                if (_zoom) { _hovered = slot; Layout(CardInstanceId.None, keepSelection: true); }
                _popup?.Show(definition, root.position + Vector3.up * root.lossyScale.y * (CardFace.Size.y * 0.5f + 20f), _rules.Experimental);
            };
            hover.Exited = () =>
            {
                _popup?.Hide();
                if (!_zoom) return;
                if (_hovered == slot) _hovered = null;
                Layout(CardInstanceId.None, keepSelection: true);
            };
            _slots.Insert(Mathf.Clamp(index, 0, _slots.Count), slot);
            Layout(CardInstanceId.None);
        }

        private void Remove(CardInstanceId id)
        {
            var slot = _slots.Find(s => s.Id == id);
            if (slot == null) return;
            if (_hovered == slot) _hovered = null;
            _slots.Remove(slot);
            Destroy(slot.Root.gameObject);
            Layout(CardInstanceId.None);
        }

        private void Layout(CardInstanceId selected, bool keepSelection = false)
        {
            if (keepSelection) selected = _lastSelected; else _lastSelected = selected;
            float step = CardSize.x + Spacing;
            float start = -(_slots.Count - 1) * step * 0.5f;
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                bool hovered = _zoom && slot == _hovered;
                float lift = slot.Id == selected ? SelectedLift : 0f;
                // Увеличенная карта растёт от своего внутреннего края (у нижней руки — вверх), не сдвигаясь:
                // курсор остаётся внутри карты и не возникает цикл «навели — увеличилась — ушли — уменьшилась».
                if (hovered) lift += (_top ? -1f : 1f) * (ZoomScale - 1f) * CardSize.y * 0.5f;
                slot.Root.anchoredPosition = new Vector2(start + i * step, lift);
                slot.Root.localScale = Vector3.one * (hovered ? ZoomScale : 1f);
                slot.Root.SetSiblingIndex(i);
            }
            if (_hovered != null && _slots.Contains(_hovered)) _hovered.Root.SetAsLastSibling();
        }

        private static Color ArtTint(bool dim) => dim ? new Color(0.72f, 0.72f, 0.72f, 1f) : Color.white;

        private Color Paper(bool dim) => WithAlpha(dim ? Color.Lerp(_config.PaperColor, Color.black, 0.45f) : _config.PaperColor, 1f);

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}

namespace Fortuna.Game.UI
{
    /// <summary>Сообщает руке, что мышь наведена на карту / ушла с неё (увеличение карты, FIXES_v2 §5).</summary>
    public sealed class CardHover : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public System.Action Entered;
        public System.Action Exited;
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData) => Entered?.Invoke();
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData) => Exited?.Invoke();
    }
}
