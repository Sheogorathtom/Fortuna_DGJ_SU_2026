using System.Collections;
using System.Collections.Generic;
using Fortuna.Core.Events;
using UnityEngine;

namespace Fortuna.Game.Presentation
{
    /// <summary>Буря и сужение поля (FIXES_v2 §2–§3): подсветка за раунд, исчезновение колонок, сдвиг юнитов, удар Бури.</summary>
    public sealed class BattleClockPresenters : IPresenterModule
    {
        private readonly PresentationContext _ctx;

        public BattleClockPresenters(PresentationContext context) => _ctx = context;

        public void Install(EventPlayer player)
        {
            player.On<ShrinkWarning>(OnWarning);
            player.On<BoardShrunk>(OnShrunk);
            player.On<UnitRelocated>(OnRelocated);
            player.On<StormHit>(OnStorm);
        }

        private IEnumerator OnWarning(ShrinkWarning e)
        {
            // Без красной подсветки и без баннера: предупреждение только в журнале (Hud.Log).
            _ctx.Hud.Log("The outer columns will vanish at the end of the round");
            yield break;
        }

        private IEnumerator OnShrunk(BoardShrunk e)
        {
            _ctx.Board.ApplyShrink(e.MinCol, e.MaxCol);
            _ctx.Hud.Log("The board shrank");
            yield return new WaitForSeconds(_ctx.Config.HitSeconds);
        }

        private IEnumerator OnRelocated(UnitRelocated e)
        {
            var view = _ctx.FindUnit(e.UnitId);
            if (view == null) yield break;
            yield return view.MoveAlong(new List<Vector3> { _ctx.Board.GridToWorld(e.To) });
        }

        private IEnumerator OnStorm(StormHit e)
        {
            // Без баннера: удар Бури только в журнале (урон генералов виден на доске).
            _ctx.Hud.Log($"Storm: both generals −{e.Damage}");
            yield break;
        }
    }
}
