using System.Collections.Generic;
using System.Linq;

namespace Fortuna.Core.Auction
{
    /// <summary>Колода аукциона и способности, которые в неё не попали.</summary>
    public sealed class AuctionDeck
    {
        public IReadOnlyList<string> Cards { get; }
        public IReadOnlyList<string> ExcludedAbilities { get; }

        public AuctionDeck(IReadOnlyList<string> cards, IReadOnlyList<string> excludedAbilities)
        {
            Cards = cards;
            ExcludedAbilities = excludedAbilities;
        }
    }

    /// <summary>
    /// Собирает 14 карт аукциона (GDD §4): юниты по CopiesPerUnit копий каждого типа и AbilitiesPerAuction
    /// разных способностей из пула. Способности, не попавшие на прошлый аукцион, попадают гарантированно,
    /// остальные места случайны. Свободный режим тасует всё; ограниченный — юниты, затем способности.
    /// </summary>
    public static class AuctionDeckBuilder
    {
        /// <param name="guaranteedAbilities">Способности, не попавшие на прошлый аукцион (null — первый раунд).</param>
        public static AuctionDeck Build(AuctionRules rules, GameRandom random, IEnumerable<string> guaranteedAbilities = null)
        {
            rules.Validate();

            var units = new List<string>();
            foreach (var type in rules.UnitTypes)
                for (int i = 0; i < rules.CopiesPerUnit; i++) units.Add(type);

            var guaranteed = (guaranteedAbilities ?? Enumerable.Empty<string>())
                .Where(rules.AbilityPool.Contains).Distinct().ToList();
            random.Shuffle(guaranteed);
            var abilities = guaranteed.Take(rules.AbilitiesPerAuction).ToList();

            var rest = rules.AbilityPool.Where(a => !abilities.Contains(a)).ToList();
            random.Shuffle(rest);
            abilities.AddRange(rest.Take(rules.AbilitiesPerAuction - abilities.Count));

            var excluded = rules.AbilityPool.Where(a => !abilities.Contains(a)).ToList();

            List<string> deck;
            if (rules.Mode == AuctionMode.Restricted)
            {
                random.Shuffle(units);
                random.Shuffle(abilities);
                deck = units.Concat(abilities).ToList();
            }
            else
            {
                deck = units.Concat(abilities).ToList();
                random.Shuffle(deck);
            }
            return new AuctionDeck(deck, excluded);
        }
    }
}
