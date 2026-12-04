using Fortuna.Core;
using Fortuna.Core.Auction;
using Fortuna.Core.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fortuna.Game.Auction
{
    /// <summary>
    /// Ввод игрока на аукционе: кнопки и клавиши → AuctionBidInput (чистая логика ядра) → команды контроллеру.
    /// Пока идут анимации или ход бота — всё заблокировано.
    /// Клавиши: 1 / 2 / 5 — повышение, Enter — поставить, Backspace — сброс, P — пас.
    /// </summary>
    [RequireComponent(typeof(AuctionController))]
    public sealed class AuctionInputController : MonoBehaviour
    {
        [SerializeField] private PlayerId _side = PlayerId.Left;

        private AuctionController _controller;
        private AuctionBidInput _input;
        private string _lotKey;

        private void Awake()
        {
            _controller = GetComponent<AuctionController>();
            _input = new AuctionBidInput(_side);
            _controller.Initialized += Wire;
        }

        private void Wire(AuctionController controller)
        {
            var hud = controller.Hud;
            hud.Plus1.onClick.AddListener(() => Raise(1));
            hud.Plus2.onClick.AddListener(() => Raise(2));
            hud.Plus5.onClick.AddListener(() => Raise(5));
            hud.ResetButton.onClick.AddListener(_input.Reset);
            hud.PassButton.onClick.AddListener(Pass);
            hud.PlaceButton.onClick.AddListener(Place);
        }

        private bool Ready => _controller.Engine != null && !_controller.IsBusy && _input.IsMyDecision(_controller.Engine);

        private void Update()
        {
            var engine = _controller.Engine;
            var hud = _controller.Hud;
            if (engine == null || hud == null) return;

            // Новый лот или ход соперника — набранное повышение сбрасывается.
            var state = engine.State;
            string key = $"{state.LotNumber}:{state.CurrentBid}:{state.ToAct}";
            if (key != _lotKey)
            {
                _lotKey = key;
                _input.Reset();
            }

            if (!Ready)
            {
                hud.SetButtons(false, false, false, false, false, false);
                if (!_controller.IsBusy && !state.IsOver)
                {
                    hud.SetActive(state.ToAct);
                    hud.SetHint(state.IsWaitingFor(_side.Opponent()) ? "Бот думает…" : "Делайте ставки, чтобы получить карту. Побеждает наивысшая ставка.");
                }
                return;
            }

            bool free = _input.IsFreeChoice(engine);
            hud.SetActive(_side);
            hud.SetBids(state.CurrentBid, _input.Total(engine), free);
            hud.SetButtons(_input.CanAdd(engine, 1), _input.CanAdd(engine, 2), _input.CanAdd(engine, 5),
                _input.Raise > 0, _input.CanPass(engine), _input.CanPlace(engine));
            hud.SetHint(Hint(engine, free));

            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) Raise(1);
            if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) Raise(2);
            if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) Raise(5);
            if (keyboard.backspaceKey.wasPressedThisFrame) _input.Reset();
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) Place();
            if (keyboard.pKey.wasPressedThisFrame) Pass();
        }

        private string Hint(AuctionEngine engine, bool free)
        {
            var state = engine.State;
            if (free) return "У бота нет монет: возьмите карту бесплатно или пасуйте — тогда она уйдёт ему.";
            if (!_input.CanAdd(engine, 1) && _input.Raise == 0) return "Не хватает монет повысить — только пас.";
            if (!state.HighBidder.HasValue) return $"Вы открываете лот: поставьте хотя бы {engine.Rules.MinOpeningBid}.";
            return "Повысьте ставку (+1 / +2 / +5 → «Поставить») или пасуйте: карта уйдёт автору последней ставки.";
        }

        private void Raise(int amount)
        {
            if (Ready && _input.CanAdd(_controller.Engine, amount)) _input.Add(_controller.Engine, amount);
        }

        private void Place()
        {
            if (!Ready || !_input.CanPlace(_controller.Engine)) return;
            _controller.Execute(_input.PlaceCommand(_controller.Engine));
            _input.Reset();
        }

        private void Pass()
        {
            if (!Ready || !_input.CanPass(_controller.Engine)) return;
            _controller.Execute(_input.PassCommand());
            _input.Reset();
        }
    }
}
