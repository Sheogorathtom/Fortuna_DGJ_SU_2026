using Fortuna.AI;
using Fortuna.Core;
using UnityEngine;

namespace Fortuna.Game.Auction
{
    /// <summary>
    /// Бот на аукционе: ждёт конца анимаций, «думает» 0,5–1 с (GDD §5) и ходит той же командой, что и игрок.
    /// Веса оценки ставок — в MatchConfig.
    /// </summary>
    [RequireComponent(typeof(AuctionController))]
    public sealed class AuctionBotController : MonoBehaviour
    {
        [SerializeField] private PlayerId _side = PlayerId.Right;
        [Tooltip("Пауза перед решением бота (сек): случайная в этих пределах.")]
        [SerializeField] private Vector2 _thinkSeconds = new Vector2(0.5f, 1f);

        private AuctionController _controller;
        private IAuctionBidder _bidder;
        private float _wait = -1f;

        private void Awake()
        {
            _controller = GetComponent<AuctionController>();
            _controller.Initialized += c =>
                _bidder = new ValueAuctionBidder(c.Catalog, c.Config != null ? c.Config.AuctionBot : null);
        }

        private void Update()
        {
            var engine = _controller.Engine;
            if (_bidder == null || engine == null || _controller.IsBusy || !engine.State.IsWaitingFor(_side))
            {
                _wait = -1f;
                return;
            }

            if (_wait < 0f) _wait = Random.Range(_thinkSeconds.x, _thinkSeconds.y);
            _wait -= Time.deltaTime;
            if (_wait > 0f) return;

            _wait = -1f;
            _controller.Execute(_bidder.ChooseAction(engine, _side));
        }
    }
}
