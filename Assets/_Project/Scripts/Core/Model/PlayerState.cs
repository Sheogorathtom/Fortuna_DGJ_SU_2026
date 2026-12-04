using System;
using System.Collections.Generic;
using Fortuna.Core.Cards;

namespace Fortuna.Core
{
    /// <summary>Ресурсы одной стороны в бою: мана и рука (7 карт из аукциона, без колоды и добора).</summary>
    public sealed class PlayerState
    {
        private readonly List<CardInstance> _hand;

        public PlayerId Id { get; }
        public UnitId GeneralId { get; internal set; }

        /// <summary>Текущий запас маны в этом ходу.</summary>
        public int Mana { get; private set; }

        /// <summary>Максимум маны этого хода (растёт до GameRules.MaxMana).</summary>
        public int MaxMana { get; private set; }

        /// <summary>Сколько своих ходов игрок начал (1 — идёт первый ход).</summary>
        public int TurnsStarted { get; internal set; }

        public IReadOnlyList<CardInstance> Hand => _hand;

        internal List<CardInstance> HandCards => _hand;

        internal PlayerState(PlayerId id) : this(id, new List<CardInstance>()) { }

        private PlayerState(PlayerId id, List<CardInstance> hand)
        {
            Id = id;
            _hand = hand;
        }

        public bool CanAfford(int cost) => cost >= 0 && cost <= Mana;

        public CardInstance FindInHand(CardInstanceId id)
        {
            foreach (var card in _hand)
                if (card.Id == id) return card;
            return null;
        }

        /// <summary>Восполняет запас до нового максимума; остаток прошлого хода не копится.</summary>
        internal void RefillMana(int maxMana)
        {
            if (maxMana < 0) throw new ArgumentOutOfRangeException(nameof(maxMana));
            MaxMana = maxMana;
            Mana = maxMana;
        }

        internal bool TrySpendMana(int cost)
        {
            if (!CanAfford(cost)) return false;
            Mana -= cost;
            return true;
        }

        // Экземпляры карт неизменяемы — копируем только список.
        internal PlayerState Clone() => new PlayerState(Id, new List<CardInstance>(_hand))
        {
            GeneralId = GeneralId,
            Mana = Mana,
            MaxMana = MaxMana,
            TurnsStarted = TurnsStarted,
        };
    }
}
