using System.Collections.Generic;
using Fortuna.Core.Cards;
using Fortuna.Core.Effects;

namespace Fortuna.Game.UI
{
    /// <summary>
    /// Текст карты собирается из её данных (статы, эффекты, цель), а не пишется вручную,
    /// поэтому новая карта из готовых эффектов сразу получает описание. Новый эффект — новая ветка здесь.
    /// </summary>
    public static class CardText
    {
        public static string Stats(CardDefinition card) =>
            card.Kind == CardKind.Unit ? $"ATK {card.UnitStats.Attack}   HP {card.UnitStats.MaxHp}" : "Способность";

        public static string Describe(CardDefinition card)
        {
            var lines = new List<string>();
            foreach (var effect in card.Effects)
                lines.Add(DescribeEffect(effect, card.Target));

            if (card.Kind == CardKind.Unit && lines.Count == 0) lines.Add($"Ход {card.UnitStats.MoveRange}");
            return string.Join("\n", lines);
        }

        private static string DescribeEffect(IEffect effect, TargetRequirement target)
        {
            switch (effect)
            {
                case DamageEffect damage: return $"{damage.Amount} урона {TargetName(target)}";
                case HealEffect heal: return $"Лечит {heal.Amount} {TargetName(target)}" + (target.Mode == TargetMode.Optional ? " (по желанию)" : "");
                case AreaDamageEffect area: return $"{area.Amount} урона всем юнитам";
                default: return effect.GetType().Name;
            }
        }

        private static string TargetName(TargetRequirement target)
        {
            switch (target.Filter)
            {
                case TargetFilter.NonGeneralUnit: return "юниту (не генералу)";
                default: return "любому юниту";
            }
        }
    }
}
