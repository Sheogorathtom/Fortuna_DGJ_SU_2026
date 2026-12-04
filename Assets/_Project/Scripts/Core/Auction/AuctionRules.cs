using System;
using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Cards;

namespace Fortuna.Core.Auction
{
    public enum AuctionMode
    {
        /// <summary>Все 14 карт перемешаны, каждому 7.</summary>
        Free,
        /// <summary>Сначала юниты, затем способности; каждому ровно UnitsPerPlayer юнитов и AbilitiesPerPlayer способностей.</summary>
        Restricted,
    }

    /// <summary>
    /// Все числа и списки аукциона (GDD §2, §4). Код правил читает только отсюда; слой Game заполнит из MatchConfig.
    /// </summary>
    public sealed class AuctionRules
    {
        public AuctionMode Mode { get; set; } = AuctionMode.Free;

        public int StartingCoins { get; set; } = 20;
        public int CardsPerPlayer { get; set; } = 7;
        public int MinOpeningBid { get; set; } = 1;

        /// <summary>Лимиты типа в ограниченном режиме.</summary>
        public int UnitsPerPlayer { get; set; } = 3;
        public int AbilitiesPerPlayer { get; set; } = 4;

        /// <summary>Типы юнитов на аукционе и число копий каждого (по GDD — 3 типа по 2 копии).</summary>
        public IReadOnlyList<string> UnitTypes { get; set; } = CardIds.Units;
        public int CopiesPerUnit { get; set; } = 2;

        /// <summary>Пул способностей и сколько разных из него попадает на аукцион (по GDD — 8 из 9).</summary>
        public IReadOnlyList<string> AbilityPool { get; set; } = CardIds.Abilities;
        public int AbilitiesPerAuction { get; set; } = 8;

        public int UnitCount => UnitTypes.Count * CopiesPerUnit;
        public int DeckSize => UnitCount + AbilitiesPerAuction;

        /// <summary>Независимая копия (матч подправляет монеты на раунд). Списки карт неизменяемы и разделяются.</summary>
        public AuctionRules Clone() => (AuctionRules)MemberwiseClone();

        public bool IsUnit(string cardId) => UnitTypes.Contains(cardId);

        /// <summary>Бросает исключение, если числа не сходятся (например, карт не хватает, чтобы каждый получил ровно свою долю).</summary>
        public void Validate()
        {
            if (StartingCoins < 0) throw new InvalidOperationException("StartingCoins must be >= 0.");
            if (CardsPerPlayer <= 0) throw new InvalidOperationException("CardsPerPlayer must be positive.");
            if (MinOpeningBid < 1) throw new InvalidOperationException("MinOpeningBid must be >= 1.");
            if (CopiesPerUnit < 0) throw new InvalidOperationException("CopiesPerUnit must be >= 0.");
            if (UnitTypes == null || AbilityPool == null) throw new InvalidOperationException("Card lists are required.");
            if (UnitTypes.Distinct().Count() != UnitTypes.Count) throw new InvalidOperationException("Unit types must be distinct.");
            if (AbilityPool.Distinct().Count() != AbilityPool.Count) throw new InvalidOperationException("Ability pool must be distinct.");
            if (UnitTypes.Intersect(AbilityPool).Any()) throw new InvalidOperationException("A card cannot be both a unit and an ability.");
            if (AbilitiesPerAuction < 0 || AbilitiesPerAuction > AbilityPool.Count)
                throw new InvalidOperationException($"AbilitiesPerAuction must be within 0..{AbilityPool.Count}.");

            if (DeckSize != 2 * CardsPerPlayer)
                throw new InvalidOperationException($"Auction deck has {DeckSize} cards, but two players need exactly {2 * CardsPerPlayer}.");

            if (Mode == AuctionMode.Restricted)
            {
                if (UnitsPerPlayer + AbilitiesPerPlayer != CardsPerPlayer)
                    throw new InvalidOperationException("UnitsPerPlayer + AbilitiesPerPlayer must equal CardsPerPlayer.");
                if (UnitCount != 2 * UnitsPerPlayer)
                    throw new InvalidOperationException($"Restricted mode needs {2 * UnitsPerPlayer} units, deck has {UnitCount}.");
                if (AbilitiesPerAuction != 2 * AbilitiesPerPlayer)
                    throw new InvalidOperationException($"Restricted mode needs {2 * AbilitiesPerPlayer} abilities, deck has {AbilitiesPerAuction}.");
            }
        }

        /// <summary>Проверка, что все карты аукциона есть в каталоге боя и правильного типа.</summary>
        public void ValidateAgainst(CardCatalog catalog)
        {
            foreach (var id in UnitTypes)
                if (!catalog.TryGet(id, out var card) || card.Kind != CardKind.Unit)
                    throw new InvalidOperationException($"Auction unit '{id}' is not a unit card in the catalog.");
            foreach (var id in AbilityPool)
                if (!catalog.TryGet(id, out var card) || card.Kind != CardKind.Spell)
                    throw new InvalidOperationException($"Auction ability '{id}' is not an ability card in the catalog.");
        }
    }
}
