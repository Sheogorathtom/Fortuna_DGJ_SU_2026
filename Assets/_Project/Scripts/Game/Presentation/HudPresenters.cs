using System.Collections;
using Fortuna.Core;
using Fortuna.Core.Events;
using UnityEngine;

namespace Fortuna.Game.Presentation
{
    /// <summary>
    /// HUD обновляется только по событиям (а не чтением GameState), поэтому цифры меняются
    /// синхронно с анимациями, а не раньше них.
    /// </summary>
    public sealed class HudPresenters : IPresenterModule
    {
        private readonly PresentationContext _ctx;
        private readonly System.Collections.Generic.HashSet<UnitId> _generals = new System.Collections.Generic.HashSet<UnitId>();

        public HudPresenters(PresentationContext context) => _ctx = context;

        public void Install(EventPlayer player)
        {
            player.On<UnitSpawned>(e =>
            {
                if (e.DefinitionId != _ctx.Rules.GeneralStats.DefinitionId) return;
                _generals.Add(e.UnitId);
                _ctx.Hud.SetGeneralHp(e.Owner, e.Hp);
            });
            player.On<UnitDamaged>(e => UpdateGeneralHp(e.UnitId, e.HpAfter));
            player.On<UnitHealed>(e => UpdateGeneralHp(e.UnitId, e.HpAfter));
            player.On<UnitDied>(e => { if (e.WasGeneral) _ctx.Hud.SetGeneralHp(e.Owner, 0); });

            player.On<ManaChanged>(e => _ctx.Hud.SetMana(e.Player, e.Mana, e.MaxMana));
            player.On<CardDrawn>(e => _ctx.Hud.ChangeCards(e.Player, handDelta: 1, deckDelta: -1));
            player.On<CardBurned>(e => _ctx.Hud.ChangeCards(e.Player, handDelta: 0, deckDelta: -1));
            player.On<CardPlayed>(OnCardPlayed);
            player.On<CardReplaced>(e => _ctx.Hud.Log($"{_ctx.Config.SideName(e.Player)}: Replace"));
            player.On<CardDrawFailed>(e => _ctx.Hud.Log($"{_ctx.Config.SideName(e.Player)}: колода пуста! −{_ctx.Rules.EmptyDeckDamage} HP генералу"));

            player.On<TurnStarted>(OnTurnStarted);
            player.On<GameOver>(OnGameOver);
        }

        private void UpdateGeneralHp(UnitId unitId, int hp)
        {
            if (!_generals.Contains(unitId)) return;
            var owner = _ctx.FindUnit(unitId)?.Owner;
            if (owner.HasValue) _ctx.Hud.SetGeneralHp(owner.Value, hp);
        }

        private IEnumerator OnCardPlayed(CardPlayed e)
        {
            _ctx.Hud.ChangeCards(e.Player, handDelta: -1, deckDelta: 0);
            var text = $"{_ctx.Config.SideName(e.Player)}: {_ctx.CardName(e.DefinitionId)}";
            _ctx.Hud.Log(text);
            yield return _ctx.Hud.ShowBanner(text, _ctx.Config.SideColor(e.Player), _ctx.Config.BannerSeconds * 0.75f);
        }

        private IEnumerator OnTurnStarted(TurnStarted e)
        {
            _ctx.Hud.SetActiveSide(e.Player);
            var text = $"Ход {e.TurnNumber}: {_ctx.Config.SideName(e.Player)}";
            _ctx.Hud.Log(text);
            yield return _ctx.Hud.ShowBanner(text, _ctx.Config.SideColor(e.Player), _ctx.Config.BannerSeconds);
        }

        private IEnumerator OnGameOver(GameOver e)
        {
            var text = e.Winner.HasValue ? $"Победа: {_ctx.Config.SideName(e.Winner.Value)}" : "Ничья";
            var color = e.Winner.HasValue ? _ctx.Config.SideColor(e.Winner.Value) : Color.white;
            _ctx.Hud.Log(text);
            yield return _ctx.Hud.ShowBanner(text, color, _ctx.Config.BannerSeconds);
        }
    }
}
