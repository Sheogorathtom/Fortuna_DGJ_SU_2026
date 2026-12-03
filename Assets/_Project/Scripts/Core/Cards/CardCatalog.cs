using System;
using System.Collections.Generic;

namespace Fortuna.Core.Cards
{
    /// <summary>Все карты, известные матчу, по Id.</summary>
    public sealed class CardCatalog
    {
        private readonly Dictionary<string, CardDefinition> _cards = new Dictionary<string, CardDefinition>();

        public CardCatalog(IEnumerable<CardDefinition> cards)
        {
            foreach (var card in cards)
            {
                if (_cards.ContainsKey(card.Id)) throw new ArgumentException($"Duplicate card id '{card.Id}'.");
                _cards.Add(card.Id, card);
            }
        }

        public IEnumerable<CardDefinition> All => _cards.Values;

        public bool TryGet(string id, out CardDefinition card) => _cards.TryGetValue(id, out card);

        public CardDefinition Get(string id) =>
            _cards.TryGetValue(id, out var card) ? card : throw new KeyNotFoundException($"Card '{id}' is not in the catalog.");
    }

    /// <summary>Строка состава колоды: какая карта и сколько копий.</summary>
    public sealed class DeckEntry
    {
        public string CardId { get; }
        public int Count { get; }

        public DeckEntry(string cardId, int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            CardId = cardId;
            Count = count;
        }
    }
}
