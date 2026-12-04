using System;
using System.Collections.Generic;
using Fortuna.Core.Cards;

namespace Fortuna.Core
{
    /// <summary>
    /// Ресурсы одной стороны в бою: мана, рука и колода. Колода — карты из аукциона, которых сейчас нет в руке;
    /// рука добирается из неё в начале своего хода, сыгранная карта сразу возвращается в колоду (итерация 2, баг 1.1).
    /// </summary>
    public sealed class PlayerState
    {
        private readonly List<CardInstance> _hand;
        private readonly List<CardInstance> _deck;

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

        /// <summary>Карты, которые могут выпасть при доборе (порядок не важен: добор случаен).</summary>
        public IReadOnlyList<CardInstance> Deck => _deck;

        internal List<CardInstance> DeckCards => _deck;

        internal PlayerState(PlayerId id) : this(id, new List<CardInstance>(), new List<CardInstance>()) { }

        private PlayerState(PlayerId id, List<CardInstance> hand, List<CardInstance> deck)
        {
            Id = id;
            _hand = hand;
            _deck = deck;
        }

        /// <summary>Скидка перка «Сноровка» на первую способность (0 — нет или уже потрачена).</summary>
        public int AbilityDiscount { get; internal set; }

        /// <summary>Сколько маны стоит карта этой стороне сейчас (с учётом скидки на способность).</summary>
        public int CostOf(Cards.CardData card) =>
            card.Kind == Cards.CardKind.Spell && AbilityDiscount > 0 ? System.Math.Max(0, card.ManaCost - AbilityDiscount) : card.ManaCost;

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

        // Экземпляры карт неизменяемы — копируем только списки.
        internal PlayerState Clone() => new PlayerState(Id, new List<CardInstance>(_hand), new List<CardInstance>(_deck))
        {
            GeneralId = GeneralId,
            Mana = Mana,
            MaxMana = MaxMana,
            TurnsStarted = TurnsStarted,
            AbilityDiscount = AbilityDiscount,
        };
    }
}
