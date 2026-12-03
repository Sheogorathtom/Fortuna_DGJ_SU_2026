using System;
using System.Collections.Generic;
using Fortuna.Core.Effects;

namespace Fortuna.Core.Cards
{
    public enum CardKind
    {
        /// <summary>Призывает юнита; эффекты срабатывают при призыве.</summary>
        Unit,
        /// <summary>Способность; эффекты срабатывают при розыгрыше.</summary>
        Spell,
    }

    /// <summary>
    /// Неизменяемое описание карты: цена, тип, юнит (для карт юнитов), требование к цели и список эффектов.
    /// Новая карта из готовых эффектов — это новый CardDefinition, без кода.
    /// На этапе данных его будет собирать ScriptableObject.
    /// </summary>
    public sealed class CardDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public int ManaCost { get; }
        public CardKind Kind { get; }

        /// <summary>Юнит, которого призывает карта; null у способностей.</summary>
        public UnitStats UnitStats { get; }

        public TargetRequirement Target { get; }
        public IReadOnlyList<IEffect> Effects { get; }

        private CardDefinition(string id, string displayName, int manaCost, CardKind kind, UnitStats unitStats,
            TargetRequirement target, IReadOnlyList<IEffect> effects)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Card id is required.", nameof(id));
            if (manaCost < 0) throw new ArgumentOutOfRangeException(nameof(manaCost));
            if (kind == CardKind.Unit && unitStats == null) throw new ArgumentNullException(nameof(unitStats));

            Id = id;
            DisplayName = displayName ?? id;
            ManaCost = manaCost;
            Kind = kind;
            UnitStats = unitStats;
            Target = target ?? TargetRequirement.None;
            Effects = effects ?? Array.Empty<IEffect>();
        }

        public static CardDefinition CreateUnit(string id, string displayName, int manaCost, UnitStats stats,
            TargetRequirement onSummonTarget = null, params IEffect[] onSummonEffects) =>
            new CardDefinition(id, displayName, manaCost, CardKind.Unit, stats, onSummonTarget, onSummonEffects);

        public static CardDefinition CreateSpell(string id, string displayName, int manaCost,
            TargetRequirement target, params IEffect[] effects) =>
            new CardDefinition(id, displayName, manaCost, CardKind.Spell, null, target, effects);

        public override string ToString() => $"{Id} ({ManaCost})";
    }
}
