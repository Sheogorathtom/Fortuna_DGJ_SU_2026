using System.Collections;
using Fortuna.Core;
using Fortuna.Core.Events;
using Fortuna.Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Fortuna.Game.Presentation
{
    /// <summary>
    /// Итерация 2, §2.3: разыгранная карта (игрока и бота) подлетает к камере, держится
    /// VisualConfig.CardShowcaseSeconds, затем срабатывает эффект. Клик или клавиша — пропустить.
    /// Пока показ идёт, EventPlayer занят — ввод игрока не принимается.
    /// </summary>
    public sealed class CardShowcasePresenter : IPresenterModule
    {
        private readonly PresentationContext _ctx;

        /// <summary>Чья рука внизу экрана: оттуда карта вылетает; карты другой стороны — сверху.</summary>
        public PlayerId BottomSide { get; set; } = PlayerId.Left;

        /// <summary>Карта сейчас на экране: клик пропускает показ, а не анимацию (скорость на показ не влияет).</summary>
        public bool IsShowing { get; private set; }

        public CardShowcasePresenter(PresentationContext context) => _ctx = context;

        /// <summary>Первым среди обработчиков CardPlayed: показ раньше вспышки области и эффектов.</summary>
        public void Install(EventPlayer player) => player.On<CardPlayed>(Show, first: true);

        private IEnumerator Show(CardPlayed e)
        {
            var config = _ctx.Config;
            if (config.CardShowcaseSeconds <= 0f || !_ctx.Rules.Cards.TryGet(e.DefinitionId, out var definition)) yield break;

            var canvas = _ctx.Hud.transform;
            var layer = UiFactory.Rect("Card Showcase", canvas, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.sizeDelta = Vector2.zero;
            layer.SetAsLastSibling();
            var backdrop = layer.gameObject.AddComponent<Image>(); // заодно глотает клики по кнопкам HUD
            var dark = config.CardShowcaseBackdrop;

            var face = CardFace.Build(layer, $"Showcase {definition.Id}", definition, config, e.Player);
            var label = UiFactory.Text("Who", face.Root, new Vector2(0.5f, 1f), new Vector2(0, 26), new Vector2(240, 30), 22, TMPro.TextAlignmentOptions.Center);
            label.text = e.Player == BottomSide ? "Вы играете" : "Соперник играет";

            bool bottom = e.Player == BottomSide;
            var from = new Vector2(0f, bottom ? -420f : 420f);
            var to = new Vector2(0f, 40f);
            float startScale = bottom ? 1f : 0.6f;

            IsShowing = true;
            var timer = new CardShowcaseTimer(config.CardShowcaseFlySeconds, config.CardShowcaseSeconds);
            bool first = true;
            while (!timer.IsDone)
            {
                timer.Tick(first ? 0f : Time.unscaledDeltaTime, !first && SkipPressed());
                first = false;

                float t = Smooth(timer.Presence);
                face.Root.anchoredPosition = Vector2.LerpUnclamped(from, to, t);
                face.Root.localScale = Vector3.one * Mathf.Lerp(startScale, config.CardShowcaseScale, t);
                backdrop.color = new Color(dark.r, dark.g, dark.b, dark.a * t);
                yield return null;
            }

            IsShowing = false;
            Object.Destroy(layer.gameObject);
        }

        private static bool SkipPressed()
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            return (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                   || (keyboard != null && keyboard.anyKey.wasPressedThisFrame);
        }

        private static float Smooth(float x) => x * x * (3f - 2f * x);
    }
}
