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
            _ctx.Board.ShowShrinkWarning(e.LeftColumn, e.RightColumn);
            const string text = "Крайние колонки исчезнут в конце раунда";
            _ctx.Hud.Log(text);
            yield return _ctx.Hud.ShowBanner(text, _ctx.Config.ShrinkWarningColor + new Color(0f, 0.25f, 0.25f, 0.55f), _ctx.Config.BannerSeconds);
        }

        private IEnumerator OnShrunk(BoardShrunk e)
        {
            _ctx.Board.ApplyShrink(e.MinCol, e.MaxCol);
            _ctx.Hud.Log("Поле сузилось");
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
            var text = $"Буря: оба генерала −{e.Damage}";
            _ctx.Hud.Log(text);
            yield return _ctx.Hud.ShowBanner(text, new Color(0.75f, 0.55f, 1f), _ctx.Config.BannerSeconds);
        }
    }
}
