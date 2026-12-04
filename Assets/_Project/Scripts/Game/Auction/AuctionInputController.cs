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
    /// Клавиши: 1 / 2 / 5 — набрать, Enter — поставить, Backspace — сброс, P — пас.
    /// Ставка набирается с нуля в каждом своём ходе торгов; неподходящая сумма не отправляется — открывается окно с объяснением.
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
            _controller.Initialized += Wire;
        }

        private void Wire(AuctionController controller)
        {
            _input = new AuctionBidInput(_side, controller.Match.Rules.Experimental.BidMode);
            var hud = controller.Hud;
            hud.Plus1.onClick.AddListener(() => Raise(1));
            hud.Plus2.onClick.AddListener(() => Raise(2));
            hud.Plus5.onClick.AddListener(() => Raise(5));
            hud.ResetButton.onClick.AddListener(_input.Reset);
            hud.PassButton.onClick.AddListener(Pass);
            hud.PlaceButton.onClick.AddListener(Place);
        }

        private bool Ready => _controller.Engine != null && !_controller.IsBusy && !_controller.Hud.NoticeShown && _input.IsMyDecision(_controller.Engine);

        private void Update()
        {
            var engine = _controller.Engine;
            var hud = _controller.Hud;
            if (engine == null || hud == null || _input == null) return;

            // Новый лот или новый ход торгов — набранная сумма снова 0, сколько бы ни поставил соперник.
            var state = engine.State;
            string key = $"{state.LotNumber}:{state.CurrentBid}:{state.ToAct}";
            if (key != _lotKey)
            {
                _lotKey = key;
                _input.BeginTurn(engine);
            }

            var keyboard = Keyboard.current;
            if (hud.NoticeShown)
            {
                hud.SetBids(state.CurrentBid, _input.Total(engine), _input.IsFreeChoice(engine)); // набранная сумма видна под окном
                hud.SetButtons(false, false, false, false, false, false);
                if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
                    hud.HideNotice();
                return;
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
            // «Поставить» доступна весь свой ход: неподходящая сумма объясняется окном, а не молча выключенной кнопкой.
            hud.SetButtons(_input.CanAdd(engine, 1), _input.CanAdd(engine, 2), _input.CanAdd(engine, 5),
                _input.Amount > 0, _input.CanPass(engine), true);
            hud.SetHint(Hint(engine, free));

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
            if (!_input.CanOutbid(engine)) return "Не хватает монет перебить ставку — только пас.";
            if (!state.HighBidder.HasValue) return $"Вы открываете лот: наберите ставку (не меньше {engine.Rules.MinOpeningBid}) и нажмите «Поставить».";
            return $"Наберите свою ставку целиком (больше {state.CurrentBid}) кнопками +1 / +2 / +5 → «Поставить», или пасуйте.";
        }

        private void Raise(int amount)
        {
            if (Ready && _input.CanAdd(_controller.Engine, amount)) _input.Add(_controller.Engine, amount);
        }

        private void Place()
        {
            if (!Ready) return;
            var engine = _controller.Engine;
            var problem = _input.CheckPlace(engine);
            if (problem != BidProblem.None)
            {
                ExplainProblem(engine, problem);
                return;
            }
            _controller.Execute(_input.PlaceCommand(engine));
            _input.NotePlaced(engine);
            _input.Reset();
        }

        private void ExplainProblem(AuctionEngine engine, BidProblem problem)
        {
            var state = engine.State;
            int coins = state.Get(_side).Coins;
            int amount = _input.Amount;
            switch (problem)
            {
                case BidProblem.NotEnoughCoins:
                    _controller.Hud.ShowNotice("Не хватает монет", $"Вы набрали {amount}, а у вас {coins} монет.\nНажмите «Сброс» и наберите сумму поменьше.");
                    break;
                case BidProblem.BelowOpeningMinimum:
                    _controller.Hud.ShowNotice("Ставка слишком мала", $"Вы открываете лот: ставка не меньше {engine.Rules.MinOpeningBid}.\nНаберите сумму кнопками +1 / +2 / +5.");
                    break;
                case BidProblem.NotAboveCurrent:
                    _controller.Hud.ShowNotice("Ставка слишком мала", (amount == 0 ? "Вы ещё ничего не набрали. " : $"Вы набрали {amount}. ")
                        + $"Текущая ставка {state.CurrentBid}, ваша должна быть больше.\nНаберите полную ставку, хотя бы {state.CurrentBid + 1}.");
                    break;
                default:
                    _controller.Hud.ShowNotice("Ставка не принята", "Эту ставку сейчас сделать нельзя.");
                    break;
            }
        }

        private void Pass()
        {
            if (!Ready || !_input.CanPass(_controller.Engine)) return;
            _controller.Execute(_input.PassCommand());
            _input.Reset();
        }
    }
}
