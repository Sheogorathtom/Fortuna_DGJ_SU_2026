using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Core.Auction;
using Fortuna.Core.Events;
using Fortuna.Game.Config;
using UnityEngine;

namespace Fortuna.Game.Presentation
{
    /// <summary>
    /// Звуки на события аукциона и боя. Итоги раунда, инкубатор и музыка — в MatchController (там известен исход).
    /// Клик по +1/+2/+5 и по карте в руке звучат из ввода (это не события ядра).
    /// </summary>
    public sealed class SoundPresenters : IPresenterModule
    {
        private readonly SoundPlayer _player;
        private readonly SoundConfig _config;
        private readonly HashSet<UnitId> _generals = new HashSet<UnitId>();
        private readonly Dictionary<AudioClip[], int> _lastFrame = new Dictionary<AudioClip[], int>();

        public SoundPresenters(SoundPlayer player, SoundConfig config)
        {
            _player = player;
            _config = config;
        }

        public void Install(EventPlayer events)
        {
            if (_config == null) return; // конфиг звуков не назначен — игра идёт без звука
            // Аукцион
            events.On<AuctionStarted>(e => { _player.Play(_config.Shuffle); _player.Play(_config.ShuffleLayer); });
            events.On<BidPlaced>(e => _player.Play(_config.Bid));
            events.On<BidPassed>(e => _player.Play(_config.Pass));
            events.On<LotAwarded>(e => _player.Play(_config.Buy));
            events.On<LotOpened>(e => _player.Play(_config.LotOpen));

            // Карты
            events.On<CardDealt>(e => _player.Play(_config.CardDraw));
            events.On<CardPlayed>(e => _player.Play(e.Placement.HasValue ? _config.CardPlay : _config.Spell));

            // Бой
            events.On<UnitSpawned>(OnSpawned);
            events.On<UnitMoved>(OnMoved);
            events.On<UnitAttacked>(e => _player.Play(_config.Attack));
            events.On<UnitDamaged>(OnDamaged);
            events.On<UnitDied>(e => _player.Play(_config.Death));
            events.On<UnitHealed>(e => PlayOncePerFrame(_config.Heal));
            events.On<UnitStunned>(e => _player.Play(_config.Stun));
            events.On<UnitAttackChanged>(e => { if (e.Delta > 0) PlayOncePerFrame(_config.Buff); });
            events.On<TurnStarted>(e => _player.Play(_config.TurnStart));
            events.On<ShrinkWarning>(e => _player.Play(_config.ShrinkWarn));
            events.On<BoardShrunk>(e => _player.Play(_config.BoardShrink));
        }

        private void OnSpawned(UnitSpawned e)
        {
            if (e.DefinitionId == "general") { _generals.Add(e.UnitId); return; } // генералы появляются на старте боя молча
            PlayOncePerFrame(_config.Spawn);
        }

        private void OnMoved(UnitMoved e)
        {
            if (!_generals.Contains(e.UnitId)) { _player.Play(_config.Step); return; }
            var clips = e.Path != null && e.Path.Count > 1 ? _config.GeneralStepLong : _config.GeneralStepShort;
            _player.Play(clips != null && clips.Length > 0 ? clips : _config.Step);
        }

        private void OnDamaged(UnitDamaged e)
        {
            // Без юнита-источника — способность; урон по области приходит пачкой, звук один.
            if (e.SourceId.IsNone) PlayOncePerFrame(_config.SpellImpact != null && _config.SpellImpact.Length > 0 ? _config.SpellImpact : _config.Hit);
            else _player.Play(_config.Hit);
        }

        /// <summary>Событие по области — десятки на одном кадре: звук один раз.</summary>
        private void PlayOncePerFrame(AudioClip[] clips)
        {
            if (clips == null) return;
            if (_lastFrame.TryGetValue(clips, out var frame) && frame == Time.frameCount) return;
            _lastFrame[clips] = Time.frameCount;
            _player.Play(clips);
        }
    }
}
