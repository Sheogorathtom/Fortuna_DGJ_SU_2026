using System.Collections.Generic;
using Fortuna.Core.Effects;

namespace Fortuna.Core.Cards
{
    public static class CardIds
    {
        public const string Minion = "minion";
        public const string Healer = "healer";
        public const string Strike = "strike";
        public const string Blast = "blast";
    }

    /// <summary>
    /// Стартовые карты из диздока («Юниты и карты»). Временное место для данных:
    /// на этапе 7 их заменят ассеты CardDefinition (ScriptableObject), код правил не изменится.
    /// </summary>
    public static class DefaultCards
    {
        public static CardCatalog CreateCatalog() => new CardCatalog(new[]
        {
            CardDefinition.CreateUnit(CardIds.Minion, "Миньон", manaCost: 3,
                new UnitStats(CardIds.Minion, maxHp: 3, attack: 4, moveRange: 2)),

            CardDefinition.CreateUnit(CardIds.Healer, "Хилер", manaCost: 2,
                new UnitStats(CardIds.Healer, maxHp: 3, attack: 2, moveRange: 2),
                TargetRequirement.Optional(TargetFilter.AnyUnit),
                new HealEffect(2)),

            CardDefinition.CreateSpell(CardIds.Strike, "Удар", manaCost: 1,
                TargetRequirement.Required(TargetFilter.NonGeneralUnit),
                new DamageEffect(2)),

            CardDefinition.CreateSpell(CardIds.Blast, "Взрыв", manaCost: 2,
                TargetRequirement.None,
                new AreaDamageEffect(2)),
        });

        /// <summary>
        /// Пример руки из 7 карт для тестов и отладки, пока руки не приходят из аукциона.
        /// Набор карт перерабатывается на этапе 2 (формы и пул способностей из GDD).
        /// </summary>
        public static IReadOnlyList<string> CreateSampleHand() => new[]
        {
            CardIds.Minion, CardIds.Minion, CardIds.Minion,
            CardIds.Healer, CardIds.Healer,
            CardIds.Strike, CardIds.Blast,
        };
    }
}
