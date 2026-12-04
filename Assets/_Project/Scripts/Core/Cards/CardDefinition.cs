using System;
using System.Collections.Generic;
using Fortuna.Core.Effects;
using Fortuna.Core.Shapes;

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
    /// Неизменяемое описание карты: цена, тип, юнит (для карт юнитов), цель, форма области и эффекты.
    /// Эффекты применяются к клеткам, которые вернула форма от якоря:
    /// якорь — выбранная цель, а если цели нет — клетка призыва (у способностей без цели форма якорь не использует).
    /// Новая карта из готовых форм и эффектов — это новый CardDefinition, без кода.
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

        /// <summary>Область эффектов; null — эффектов нет.</summary>
        public IAreaShape Area { get; }

        public IReadOnlyList<IEffect> Effects { get; }

        /// <summary>Сколько вариантов формы можно выбрать (диагональ — 2).</summary>
        public int VariantCount => Area?.VariantCount ?? 1;

        private CardDefinition(string id, string displayName, int manaCost, CardKind kind, UnitStats unitStats,
            TargetRequirement target, IAreaShape area, IReadOnlyList<IEffect> effects)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Card id is required.", nameof(id));
            if (manaCost < 0) throw new ArgumentOutOfRangeException(nameof(manaCost));
            if (kind == CardKind.Unit && unitStats == null) throw new ArgumentNullException(nameof(unitStats));

            target = target ?? TargetRequirement.None;
            effects = effects ?? Array.Empty<IEffect>();
            if (effects.Count > 0 && area == null)
                throw new ArgumentException($"Card '{id}' has effects but no area.", nameof(area));
            if (kind == CardKind.Spell && target.Kind == TargetKind.None && area != null && area.UsesAnchor)
                throw new ArgumentException($"Spell '{id}' has no target, so its area cannot use an anchor.", nameof(area));

            Id = id;
            DisplayName = displayName ?? id;
            ManaCost = manaCost;
            Kind = kind;
            UnitStats = unitStats;
            Target = target;
            Area = area;
            Effects = effects;
        }

        /// <param name="onSummonTarget">Цель эффектов при призыве (Хилер — свой юнит); None — область от клетки призыва.</param>
        public static CardDefinition CreateUnit(string id, string displayName, int manaCost, UnitStats stats,
            TargetRequirement onSummonTarget = null, IAreaShape area = null, params IEffect[] onSummonEffects) =>
            new CardDefinition(id, displayName, manaCost, CardKind.Unit, stats, onSummonTarget ?? TargetRequirement.None, area, onSummonEffects);

        public static CardDefinition CreateSpell(string id, string displayName, int manaCost,
            TargetRequirement target, IAreaShape area, params IEffect[] effects) =>
            new CardDefinition(id, displayName, manaCost, CardKind.Spell, null, target ?? TargetRequirement.None, area, effects);

        public override string ToString() => $"{Id} ({ManaCost})";
    }
}
