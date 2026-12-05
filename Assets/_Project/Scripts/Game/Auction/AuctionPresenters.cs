using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Fortuna.Core;
using Fortuna.Core.Auction;
using Fortuna.Core.Match;
using Fortuna.Game.Config;
using Fortuna.Game.Presentation;
using Fortuna.Game.UI;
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
                ? "Limited mode: units first, then abilities. Each player gets 3 units and 4 abilities."
                : "Place bids to get the card. The highest bid wins.");
            Hud.ShowStatus("Shuffling cards…");
            Hud.SetBids(0, 0, false);
            yield return Table.Shuffle(e.DeckSize);
        }

        private IEnumerator OnLotOpened(LotOpened e)
        {
            Hud.SetBids(0, 0, false);
            bool hidden = e.IsSecret && _controller.Match.Auction.State.Scout != PlayerId.Left; // Разведка видит тайные лоты
            string opener = e.Opener == PlayerId.Left ? "you open" : "bot opens";
            string name = hidden ? "secret lot — " + (_controller.Match.Rules.Battle.Cards.TryGet(e.CardId, out var d) && d.Kind == Fortuna.Core.Cards.CardKind.Unit ? "unit" : "ability")
                                 : $"«{CardName(e.CardId)}»" + (e.IsSecret ? " (secret, you see it)" : "");
            Hud.ShowStatus($"Lot {e.LotNumber}: {name}, {opener}");
            yield return Table.OpenLot(e.CardId, e.DeckRemaining, hidden);
        }

        private IEnumerator OnBid(BidPlaced e)
        {
            Hud.SetBids(e.Amount, e.Amount, false);
            Hud.SetActive(e.Player.Opponent());
            Hud.ShowStatus($"{Who(e.Player)}: bid {e.Amount}", _config.SideColor(e.Player));
            FloatingText.Spawn($"{e.Amount}", _config.CardBackOrnamentColor, Table.CoinCenter(e.Player) + Vector3.up * 0.8f, _config.PopupSeconds);
            yield return new WaitForSeconds(_config.AuctionPauseSeconds);
        }

        private IEnumerator OnPass(BidPassed e)
        {
            Hud.ShowStatus($"{Who(e.Player)}: pass", _config.SideColor(e.Player));
            FloatingText.Spawn("Pass", _config.PaperColor, Table.CoinCenter(e.Player) + Vector3.up * 0.8f, _config.PopupSeconds);
            yield return new WaitForSeconds(_config.AuctionPauseSeconds);
        }

        private IEnumerator OnAwarded(LotAwarded e)
        {
            string card = $"«{CardName(e.CardId)}»";
            string to = e.Winner == PlayerId.Left ? "you" : "bot";
            switch (e.Reason)
            {
                case AwardReason.Bid: Hud.ShowStatus($"{card} — {to} for {e.Price}", _config.SideColor(e.Winner)); break;
                case AwardReason.FreeTake: Hud.ShowStatus($"{card} — {to} free: opponent has no coins", _config.SideColor(e.Winner)); break;
                case AwardReason.PassedToMoneyless: Hud.ShowStatus($"{card} — {to} free after pass", _config.SideColor(e.Winner)); break;
                case AwardReason.OpponentAtLimit: Hud.ShowStatus($"{card} — {to} free: opponent is at the limit", _config.SideColor(e.Winner)); break;
                default: Hud.ShowStatus($"{card} — {to} free: nobody has coins", _config.SideColor(e.Winner)); break;
            }

            yield return Table.RevealLot(e.CardId);
            if (_controller.Match.Rules.Experimental.GameFeel)
                FloatingText.Spawn("SOLD", _config.SideColor(e.Winner), Table.LotWorldPosition + Vector3.up * 1.2f, _config.PopupSeconds * 2.5f, 2.5f);
            if (e.Price > 0) yield return Table.PayCoins(e.Winner, e.Price, Table.LotWorldPosition);
            Hud.SetCoins(e.Winner, e.CoinsAfter);
            yield return Table.AwardLot(e.Winner);
            Hud.SetCards(e.Winner, e.CardsAfter);
            Hud.SetBids(0, 0, false);
        }

        private IEnumerator OnEnded(AuctionEnded e)
        {
            Hud.SetActive(null);
            Hud.SetHint("Auction over: each player has 7 cards, leftover coins burn.");
            if (e.LeftCoinsBurned + e.RightCoinsBurned > 0) Hud.ShowStatus("Leftover coins burn");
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
            var left = Column(engine.CardsOf(PlayerId.Left), PlayerId.Left);
            var right = Column(engine.CardsOf(PlayerId.Right), PlayerId.Right);
            if (_controller.Standalone)
                Hud.ShowSummary("Auction over", left, right, "Standalone auction scene: battle is in the match scene (Match.unity).", "New auction");
            else
                Hud.ShowSummary("Auction over", left, right, "Leftover coins burned. Next — battle with these cards.", "To battle");
        }

        /// <summary>Столбец итога: заголовок стороны и каждая карта с ценой и характеристиками.</summary>
        private string Column(IEnumerable<string> cardIds, PlayerId side)
        {
            var ids = cardIds.ToList();
            var text = new StringBuilder();
            text.AppendLine($"<b>{_config.SideName(side)}</b>  <size=18>({ids.Count} cards)</size>");
            foreach (var id in ids)
            {
                if (!_controller.Catalog.TryGet(id, out var card))
                {
                    text.AppendLine(id);
                    continue;
                }
                // Одна строка на карту: название, стоимость и короткие характеристики (умещается в столбец).
                var info = card.Kind == Fortuna.Core.Cards.CardKind.Unit
                    ? CardText.Stats(card)
                    : $"{CardText.EffectCode(card)} {CardText.MainNumber(card)} {CardText.AreaCode(card)}";
                text.AppendLine($"<b>{card.DisplayName}</b>  <size=18>{card.ManaCost} mana · {info}</size>");
            }
            return text.ToString();
        }

        private string CardName(string id) => _controller.Catalog.TryGet(id, out var card) ? card.DisplayName : id;

        private string Who(PlayerId side) => side == PlayerId.Left ? "You" : "Devil";
    }
}
