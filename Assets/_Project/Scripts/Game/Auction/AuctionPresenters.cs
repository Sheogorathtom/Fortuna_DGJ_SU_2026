using System.Collections;
using System.Linq;
using System.Text;
using Fortuna.Core;
using Fortuna.Core.Auction;
using Fortuna.Core.Match;
using Fortuna.Game.Config;
using Fortuna.Game.Presentation;
using Fortuna.Game.Util;
using UnityEngine;

namespace Fortuna.Game.Auction
{
    /// <summary>
    /// События аукциона → анимации стола и значения экранного слоя. Состояние ядра не читает
    /// (кроме каталога карт для названий): всё, что видно, приходит из событий, поэтому картинка
    /// совпадает с очередью анимаций, даже если ядро уже ушло вперёд.
    /// </summary>
    public sealed class AuctionPresenters
    {
        private readonly AuctionController _controller;
        private readonly VisualConfig _config;

        public AuctionPresenters(AuctionController controller, VisualConfig config)
        {
            _controller = controller;
            _config = config;
        }

        private AuctionTableView Table => _controller.Table;
        private AuctionHud Hud => _controller.Hud;

        public void Install(EventPlayer player)
        {
            player.On<RoundStarted>(e => Hud.SetRound(e.RoundNumber, e.Attempt,
                _controller.Match.State.WinsOf(PlayerId.Left), _controller.Match.State.WinsOf(PlayerId.Right)));
            player.On<AuctionStarted>(OnStarted);
            player.On<LotOpened>(OnLotOpened);
            player.On<BidPlaced>(OnBid);
            player.On<BidPassed>(OnPass);
            player.On<LotAwarded>(OnAwarded);
            player.On<AuctionEnded>(OnEnded);
            player.On<AuctionPhaseCompleted>(OnCompleted);
        }

        private IEnumerator OnStarted(AuctionStarted e)
        {
            foreach (var side in new[] { PlayerId.Left, PlayerId.Right })
            {
                int coins = side == PlayerId.Left ? e.LeftCoins : e.RightCoins;
                Table.SetCoins(side, coins);
                Hud.SetCoins(side, coins);
                Hud.SetCards(side, 0);
            }
            Hud.SetActive(null);
            Hud.SetHint(e.Mode == AuctionMode.Restricted
                ? "Ограниченный режим: сначала юниты, затем способности. Каждому 3 юнита и 4 способности."
                : "Делайте ставки, чтобы получить карту. Побеждает наивысшая ставка.");
            Hud.ShowStatus("Карты тасуются…");
            Hud.SetBids(0, 0, false);
            yield return Table.Shuffle(e.DeckSize);
        }

        private IEnumerator OnLotOpened(LotOpened e)
        {
            Hud.SetBids(0, 0, false);
            bool hidden = e.IsSecret && _controller.Match.Auction.State.Scout != PlayerId.Left; // Разведка видит тайные лоты
            string opener = e.Opener == PlayerId.Left ? "открываете вы" : "открывает бот";
            string name = hidden ? "тайный лот — " + (_controller.Match.Rules.Battle.Cards.TryGet(e.CardId, out var d) && d.Kind == Fortuna.Core.Cards.CardKind.Unit ? "юнит" : "способность")
                                 : $"«{CardName(e.CardId)}»" + (e.IsSecret ? " (тайный, видите вы)" : "");
            Hud.ShowStatus($"Лот {e.LotNumber}: {name}, {opener}");
            yield return Table.OpenLot(e.CardId, e.DeckRemaining, hidden);
        }

        private IEnumerator OnBid(BidPlaced e)
        {
            Hud.SetBids(e.Amount, e.Amount, false);
            Hud.SetActive(e.Player.Opponent());
            Hud.ShowStatus($"{Who(e.Player)}: ставка {e.Amount}", _config.SideColor(e.Player));
            FloatingText.Spawn($"{e.Amount}", _config.CardBackOrnamentColor, Table.CoinCenter(e.Player) + Vector3.up * 0.8f, _config.PopupSeconds);
            yield return new WaitForSeconds(_config.AuctionPauseSeconds);
        }

        private IEnumerator OnPass(BidPassed e)
        {
            Hud.ShowStatus($"{Who(e.Player)}: пас", _config.SideColor(e.Player));
            FloatingText.Spawn("Пас", _config.PaperColor, Table.CoinCenter(e.Player) + Vector3.up * 0.8f, _config.PopupSeconds);
            yield return new WaitForSeconds(_config.AuctionPauseSeconds);
        }

        private IEnumerator OnAwarded(LotAwarded e)
        {
            string card = $"«{CardName(e.CardId)}»";
            string to = e.Winner == PlayerId.Left ? "вам" : "боту";
            switch (e.Reason)
            {
                case AwardReason.Bid: Hud.ShowStatus($"{card} — {to} за {e.Price}", _config.SideColor(e.Winner)); break;
                case AwardReason.FreeTake: Hud.ShowStatus($"{card} — {to} бесплатно: у соперника нет монет", _config.SideColor(e.Winner)); break;
                case AwardReason.PassedToMoneyless: Hud.ShowStatus($"{card} — {to} бесплатно после паса", _config.SideColor(e.Winner)); break;
                case AwardReason.OpponentAtLimit: Hud.ShowStatus($"{card} — {to} бесплатно: у соперника лимит", _config.SideColor(e.Winner)); break;
                default: Hud.ShowStatus($"{card} — {to} бесплатно: монет нет ни у кого", _config.SideColor(e.Winner)); break;
            }

            yield return Table.RevealLot(e.CardId);
            if (_controller.Match.Rules.Experimental.GameFeel)
                FloatingText.Spawn("ПРОДАНО", _config.SideColor(e.Winner), Table.LotWorldPosition + Vector3.up * 1.2f, _config.PopupSeconds * 1.5f, 2.5f);
            if (e.Price > 0) yield return Table.PayCoins(e.Winner, e.Price, Table.LotWorldPosition);
            Hud.SetCoins(e.Winner, e.CoinsAfter);
            yield return Table.AwardLot(e.Winner);
            Hud.SetCards(e.Winner, e.CardsAfter);
            Hud.SetBids(0, 0, false);
        }

        private IEnumerator OnEnded(AuctionEnded e)
        {
            Hud.SetActive(null);
            Hud.SetHint("Аукцион окончен: у каждого по 7 карт, остаток монет сгорает.");
            if (e.LeftCoinsBurned + e.RightCoinsBurned > 0) Hud.ShowStatus("Остаток монет сгорает");
            if (e.LeftCoinsBurned > 0) Table.StartCoroutine(Table.PayCoins(PlayerId.Left, e.LeftCoinsBurned, Table.CoinCenter(PlayerId.Left) + Vector3.up * 1.5f));
            if (e.RightCoinsBurned > 0) yield return Table.PayCoins(PlayerId.Right, e.RightCoinsBurned, Table.CoinCenter(PlayerId.Right) + Vector3.up * 1.5f);
            else yield return new WaitForSeconds(_config.CoinFlySeconds + 0.3f);
            Hud.SetCoins(PlayerId.Left, 0);
            Hud.SetCoins(PlayerId.Right, 0);
        }

        private IEnumerator OnCompleted(AuctionPhaseCompleted e)
        {
            yield return new WaitForSeconds(0.6f);
            var engine = _controller.Engine;
            var text = new StringBuilder();
            text.AppendLine("<size=48><b>Аукцион окончен</b></size>\n");
            foreach (var side in new[] { PlayerId.Left, PlayerId.Right })
            {
                var names = engine.CardsOf(side).Select(CardName);
                text.AppendLine($"<b>{_config.SideName(side)}</b>: {string.Join(", ", names)}\n");
            }
            if (_controller.Standalone)
            {
                text.AppendLine("<size=26>Отдельная сцена аукциона: бой — в сцене матча (Match.unity).</size>");
                Hud.ShowSummary(text.ToString(), "Новый аукцион");
            }
            else
            {
                text.AppendLine("<size=26>Остаток монет сгорел. Дальше — бой этими картами.</size>");
                Hud.ShowSummary(text.ToString(), "К бою");
            }
        }

        private string CardName(string id) => _controller.Catalog.TryGet(id, out var card) ? card.DisplayName : id;

        private string Who(PlayerId side) => side == PlayerId.Left ? "Вы" : "Бот";
    }
}
