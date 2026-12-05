using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Effects;
using Fortuna.Core.Shapes;

namespace Fortuna.Game.UI
{
    /// <summary>
    /// Текст карты собирается из её данных (статы, цель, форма, эффекты), а не пишется вручную,
    /// поэтому новая карта из готовых частей сразу получает описание. Новый эффект или форма — новая ветка здесь.
    /// </summary>
    public static class CardText
    {
        public static string Stats(CardData card) =>
            card.Kind == CardKind.Unit ? $"ATK {card.UnitStats.Attack}   HP {card.UnitStats.MaxHp}" : "Способность";

        public static string Describe(CardData card)
        {
            var lines = new List<string>();
            foreach (var effect in card.Effects)
                lines.Add(DescribeEffect(effect, card));

            if (card.Kind == CardKind.Unit && lines.Count == 0) lines.Add($"Ход {card.UnitStats.MoveRange}");
            return string.Join("\n", lines);
        }

        /// <summary>Длительность: «на N ходов», «до конца боя» или «сразу» (по эффектам карты).</summary>
        public static string Duration(CardData card)
        {
            var stun = card.Effects.OfType<StunEffect>().FirstOrDefault();
            if (stun != null) return $"на {stun.Turns} {Turns(stun.Turns)}";
            if (card.Effects.OfType<AttackBuffEffect>().Any()) return "до конца боя";
            return "сразу";
        }

        private static string Turns(int count)
        {
            int last = count % 10, tens = count % 100;
            if (tens >= 11 && tens <= 14) return "ходов";
            if (last == 1) return "ход";
            return last >= 2 && last <= 4 ? "хода" : "ходов";
        }

        private static string DescribeEffect(IEffect effect, CardData card)
        {
            string area = AreaName(card);
            switch (effect)
            {
                case DamageEffect damage: return $"{damage.Amount} урона: {area}";
                case HealEffect heal: return card.Target.Kind == TargetKind.FriendlyUnit
                    ? $"При призыве лечит {heal.Amount} своему юниту"
                    : $"Лечит {heal.Amount}: {area}";
                case StunEffect _: return $"Оглушение: {area}";
                case AttackBuffEffect buff: return $"+{buff.Amount} атаки юниту (не генералу), до конца боя";
                case SummonEffect summon: return $"Призывает до {summon.Count} миньонов {summon.Stats.Attack}/{summon.Stats.MaxHp} вокруг";
                default: return effect.GetType().Name;
            }
        }

        private static string AreaName(CardData card)
        {
            switch (card.Area)
            {
                case PointShape _: return "клетка";
                case RowShape _: return "весь ряд";
                case ColumnShape _: return "весь столбец";
                case DiagonalShape _: return "диагональ";
                case SquareShape square: return square.Radius == 1 ? "3×3" : $"{square.Radius * 2 + 1}×{square.Radius * 2 + 1}";
                case WholeBoardShape _: return "всё поле";
                case CrossShape _: return "крест";
                default: return "область";
            }
        }
    }
}
