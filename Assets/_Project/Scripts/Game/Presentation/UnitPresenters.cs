using System.Collections;
using System.Collections.Generic;
using Fortuna.Core.Events;
using Fortuna.Game.Units;
using Fortuna.Game.Util;
using UnityEngine;

namespace Fortuna.Game.Presentation
{
    /// <summary>Юниты на доске: появление, движение, атака, урон, лечение, смерть.</summary>
    public sealed class UnitPresenters : IPresenterModule
    {
        private readonly PresentationContext _ctx;

        public UnitPresenters(PresentationContext context) => _ctx = context;

        public void Install(EventPlayer player)
        {
            player.On<UnitSpawned>(OnSpawned);
            player.On<UnitMoved>(OnMoved);
            player.On<UnitAttacked>(OnAttacked);
            player.On<UnitDamaged>(OnDamaged);
            player.On<UnitHealed>(OnHealed);
            player.On<UnitAttackChanged>(OnAttackChanged);
            player.On<UnitDied>(OnDied);
            player.On<UnitStunned>(OnStunned);
            player.On<UnitStunEnded>(e => _ctx.FindUnit(e.UnitId)?.SetStunned(false));
            player.On<CardPlayed>(OnCardArea);
        }

        /// <summary>Вспышка области эффекта карты перед самими эффектами.</summary>
        private IEnumerator OnCardArea(CardPlayed e)
        {
            if (e.Area == null || e.Area.Count == 0) yield break;
            _ctx.Board.Highlight(e.Area, _ctx.Config.HighlightArea);
            yield return new WaitForSeconds(_ctx.Config.HitSeconds * 2f);
            _ctx.Board.ClearHighlights();
        }

        private IEnumerator OnStunned(UnitStunned e)
        {
            var view = _ctx.FindUnit(e.UnitId);
            if (view == null) yield break;

            view.SetStunned(true);
            FloatingText.Spawn("Стан", _ctx.Config.StunColor, view.transform.position + Vector3.up * 1f, _ctx.Config.PopupSeconds);
            yield return new WaitForSeconds(_ctx.Config.HitSeconds);
        }

        private IEnumerator OnSpawned(UnitSpawned e)
        {
            var view = UnitView.Create(e, _ctx.Board.GridToWorld(e.Position), _ctx.Config, _ctx.UnitsRoot);
            _ctx.Units[e.UnitId] = view;
            yield return view.Appear();
            yield return Pause();
        }

        private IEnumerator OnMoved(UnitMoved e)
        {
            var view = _ctx.FindUnit(e.UnitId);
            if (view == null) yield break;

            var points = new List<Vector3>();
            foreach (var cell in e.Path) points.Add(_ctx.Board.GridToWorld(cell));
            yield return view.MoveAlong(points);
            yield return Pause();
        }

        private IEnumerator OnAttacked(UnitAttacked e)
        {
            var attacker = _ctx.FindUnit(e.AttackerId);
            if (attacker == null) yield break;
            yield return attacker.AttackTowards(_ctx.Board.GridToWorld(e.TargetPosition));
        }

        private IEnumerator OnDamaged(UnitDamaged e)
        {
            var view = _ctx.FindUnit(e.UnitId);
            if (view == null) yield break;

            view.SetHp(e.HpAfter);
            float size = _ctx.Rules.Experimental.GameFeel ? Mathf.Min(2.4f, 1f + 0.15f * (e.Amount - 1)) : 1f; // крупнее при большом уроне
            FloatingText.Spawn($"-{e.Amount}", _ctx.Config.DamageTextColor, view.transform.position + Vector3.up * 1f, _ctx.Config.PopupSeconds, size);
            yield return view.Hit();
        }

        private IEnumerator OnHealed(UnitHealed e)
        {
            var view = _ctx.FindUnit(e.UnitId);
            if (view == null) yield break;

            view.SetHp(e.HpAfter);
            FloatingText.Spawn($"+{e.Amount}", _ctx.Config.HealTextColor, view.transform.position + Vector3.up * 1f, _ctx.Config.PopupSeconds);
            yield return new WaitForSeconds(_ctx.Config.HitSeconds);
        }

        private IEnumerator OnAttackChanged(UnitAttackChanged e)
        {
            var view = _ctx.FindUnit(e.UnitId);
            if (view == null) yield break;

            view.SetAttack(e.AttackAfter);
            FloatingText.Spawn($"+{e.Delta} АТК", _ctx.Config.AttackBadgeColor, view.transform.position + Vector3.up * 1f, _ctx.Config.PopupSeconds);
            yield return new WaitForSeconds(_ctx.Config.HitSeconds);
        }

        private IEnumerator OnDied(UnitDied e)
        {
            var view = _ctx.FindUnit(e.UnitId);
            if (view == null) yield break;

            _ctx.Units.Remove(e.UnitId);
            yield return view.Die();
        }

        private IEnumerator Pause()
        {
            if (_ctx.Config.PauseBetweenActions > 0f) yield return new WaitForSeconds(_ctx.Config.PauseBetweenActions);
        }
    }
}
