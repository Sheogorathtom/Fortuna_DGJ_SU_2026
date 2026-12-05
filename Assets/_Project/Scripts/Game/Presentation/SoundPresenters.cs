using Fortuna.Core.Auction;
using Fortuna.Core.Events;
using Fortuna.Game.Config;

namespace Fortuna.Game.Presentation
{
    /// <summary>
    /// Звуки на события аукциона и боя. Итоги раунда, инкубатор и музыка — в MatchController (там известен исход).
    /// </summary>
    public sealed class SoundPresenters : IPresenterModule
    {
        private readonly SoundPlayer _player;
        private readonly SoundConfig _config;

        public SoundPresenters(SoundPlayer player, SoundConfig config)
        {
            _player = player;
            _config = config;
        }

        public void Install(EventPlayer events)
        {
            if (_config == null) return; // конфиг звуков не назначен — игра идёт без звука
            // Аукцион
            events.On<BidPlaced>(e => _player.Play(_config.Bid));
            events.On<BidPassed>(e => _player.Play(_config.Pass));
            events.On<LotAwarded>(e => _player.Play(_config.Buy));
            events.On<LotOpened>(e => _player.Play(_config.LotOpen));

            // Карты
            events.On<CardDealt>(e => _player.Play(_config.CardDraw));
            events.On<CardPlayed>(e => _player.Play(e.Placement.HasValue ? _config.CardPlay : _config.Spell));

            // Бой
            events.On<UnitMoved>(e => _player.Play(_config.Step));
            events.On<UnitAttacked>(e => _player.Play(_config.Attack));
            events.On<UnitDamaged>(e => _player.Play(_config.Hit));
            events.On<UnitDied>(e => _player.Play(_config.Death));
            events.On<UnitHealed>(e => _player.Play(_config.Heal));
            events.On<UnitStunned>(e => _player.Play(_config.Stun));
        }
    }
}
