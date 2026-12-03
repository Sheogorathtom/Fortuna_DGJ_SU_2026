using System;
using System.Collections.Generic;

namespace Fortuna.Core
{
    /// <summary>
    /// Детерминированный генератор (xorshift32). Живёт внутри GameState и копируется вместе с ним:
    /// один и тот же seed → одна и та же партия (тесты, реплеи), а копия для бота не сбивает настоящий матч.
    /// System.Random не подходит: его состояние нельзя скопировать.
    /// </summary>
    public sealed class GameRandom
    {
        private uint _state;

        public GameRandom(int seed)
        {
            _state = (uint)seed;
            if (_state == 0) _state = 0x9E3779B9;
        }

        private GameRandom(uint state) => _state = state;

        /// <summary>Случайное число в диапазоне [0, maxExclusive).</summary>
        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return (int)(_state % (uint)maxExclusive);
        }

        /// <summary>Тасование Фишера — Йетса.</summary>
        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        public GameRandom Clone() => new GameRandom(_state);
    }
}
