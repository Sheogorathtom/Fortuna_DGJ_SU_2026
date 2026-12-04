using System;
using System.Collections.Generic;

namespace Fortuna.Core.Cards
{
    /// <summary>Все карты, известные матчу, по Id.</summary>
    public sealed class CardCatalog
    {
        private readonly Dictionary<string, CardData> _cards = new Dictionary<string, CardData>();

        public CardCatalog(IEnumerable<CardData> cards)
        {
            foreach (var card in cards)
            {
                if (_cards.ContainsKey(card.Id)) throw new ArgumentException($"Duplicate card id '{card.Id}'.");
                _cards.Add(card.Id, card);
            }
        }

        public IEnumerable<CardData> All => _cards.Values;

        public bool TryGet(string id, out CardData card) => _cards.TryGetValue(id, out card);

        public CardData Get(string id) =>
            _cards.TryGetValue(id, out var card) ? card : throw new KeyNotFoundException($"Card '{id}' is not in the catalog.");
    }
}
