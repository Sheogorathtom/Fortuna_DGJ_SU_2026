using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Effects;
using Fortuna.Core.Match;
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
            card.Kind == CardKind.Unit ? $"ATK {card.UnitStats.Attack}   HP {card.UnitStats.MaxHp}" : "Ability";

        public static string Describe(CardData card)
        {
            var lines = new List<string>();
            foreach (var effect in card.Effects)
                lines.Add(DescribeEffect(effect, card));

            if (card.Kind == CardKind.Unit && lines.Count == 0) lines.Add($"Turn {card.UnitStats.MoveRange}");
            return string.Join("\n", lines);
        }

        /// <summary>Длительность: «на N ходов», «до конца боя» или «сразу» (по эффектам карты).</summary>
        public static string Duration(CardData card)
        {
            var stun = card.Effects.OfType<StunEffect>().FirstOrDefault();
            if (stun != null) return $"for {stun.Turns} {Turns(stun.Turns)}";
            if (card.Effects.OfType<AttackBuffEffect>().Any()) return "until battle end";
            return "instant";
        }

        /// <summary>Короткая строка для карты: главное число способности (урон, лечение, бафф, ходы стана, число миньонов).</summary>
        public static string MainNumber(CardData card)
        {
            var effect = card.Effects.FirstOrDefault();
            switch (effect)
            {
                case DamageEffect damage: return damage.Amount.ToString();
                case HealEffect heal: return heal.Amount.ToString();
                case AttackBuffEffect buff: return "+" + buff.Amount;
                case StunEffect stun: return stun.Turns.ToString();
                case SummonEffect summon: return summon.Count.ToString();
                default: return "";
            }
        }

        /// <summary>Короткое слово: что делает способность.</summary>
        public static string ShortLabel(CardData card)
        {
            switch (card.Effects.FirstOrDefault())
            {
                case DamageEffect _: return "damage";
                case HealEffect _: return "heal";
                case AttackBuffEffect _: return "attack";
                case StunEffect _: return "stun";
                case SummonEffect _: return "minions";
                default: return "";
            }
        }

        /// <summary>Короткое слово: область (клетка, ряд, 3×3…).</summary>
        public static string ShortArea(CardData card)
        {
            switch (card.Area)
            {
                case null: return "";
                case PointShape _: return "cell";
                case RowShape _: return "row";
                case ColumnShape _: return "column";
                case DiagonalShape _: return "diag.";
                case SquareShape square: return square.Radius == 1 ? "3×3" : $"{square.Radius * 2 + 1}×{square.Radius * 2 + 1}";
                case WholeBoardShape _: return "board";
                case CrossShape _: return "cross";
                default: return "";
            }
        }

        /// <summary>Код эффекта для карты (английский): DMG, HEAL, BUFF, STUN, SUM.</summary>
        public static string EffectCode(CardData card)
        {
            switch (card.Effects.FirstOrDefault())
            {
                case DamageEffect _: return "DMG";
                case HealEffect _: return "HEAL";
                case AttackBuffEffect _: return "BUFF";
                case StunEffect _: return "STUN";
                case SummonEffect _: return "SUM";
                default: return "";
            }
        }

        /// <summary>Код области для карты (английский): 1, ROW, COL, DIAG, 3x3, ALL, +.</summary>
        public static string AreaCode(CardData card)
        {
            switch (card.Area)
            {
                case PointShape _: return "1";
                case RowShape _: return "ROW";
                case ColumnShape _: return "COL";
                case DiagonalShape _: return "DIAG";
                case SquareShape square: return square.Radius == 1 ? "3x3" : $"{square.Radius * 2 + 1}x{square.Radius * 2 + 1}";
                case WholeBoardShape _: return "ALL";
                case CrossShape _: return "+";
                default: return "";
            }
        }

        /// <summary>Короткая длительность: «N ход(а)», «бой» или «сразу».</summary>
        public static string ShortDuration(CardData card)
        {
            var stun = card.Effects.OfType<StunEffect>().FirstOrDefault();
            if (stun != null) return $"{stun.Turns} {Turns(stun.Turns)}";
            if (card.Effects.OfType<AttackBuffEffect>().Any()) return "battle";
            return "instant";
        }

        /// <summary>Короткое описание для окна при наведении (английский, 1–2 строки): что делает карта, как и когда.</summary>
        public static string Brief(CardData card, ExperimentalRules ex = null)
        {
            var lines = new List<string>();
            if (card.Kind == CardKind.Unit)
            {
                lines.Add($"Moves {card.UnitStats.MoveRange}. Attacks an adjacent enemy.");
                foreach (var effect in card.Effects)
                {
                    switch (effect)
                    {
                        case HealEffect heal: lines.Add($"On summon: heals {heal.Amount} to one of your units or your general."); break;
                        case SummonEffect summon:
                            int count = ex != null && ex.MageFewerMinions ? ex.MageMinionCount : summon.Count;
                            string acts = ex != null && ex.MinionsWait ? "act from your next turn" : "act at once";
                            lines.Add($"On summon: summons up to {count} minions ({summon.Stats.Attack}/{summon.Stats.MaxHp}) next to it; they {acts}.");
                            break;
                        default: lines.Add(DescribeEffectBrief(effect, card)); break;
                    }
                }
                lines.Add("Acts from your next turn.");
            }
            else
            {
                foreach (var effect in card.Effects) lines.Add(DescribeEffectBrief(effect, card));
            }
            return string.Join("\n", lines);
        }

        private static string DescribeEffectBrief(IEffect effect, CardData card)
        {
            string area = AreaName(card);
            switch (effect)
            {
                case DamageEffect damage: return $"Deals {damage.Amount} damage to {area}.";
                case HealEffect heal: return $"Heals {heal.Amount} HP to {area}.";
                case StunEffect stun: return $"Stuns {area} for {stun.Turns} {Turns(stun.Turns)}.";
                case AttackBuffEffect buff: return $"+{buff.Amount} attack to one unit (not general) until battle ends.";
                default: return "";
            }
        }

        private static string Turns(int count)
        {
            int last = count % 10, tens = count % 100;
            if (tens >= 11 && tens <= 14) return "turns";
            if (last == 1) return "turn";
            return last >= 2 && last <= 4 ? "turns" : "turns";
        }

        private static string DescribeEffect(IEffect effect, CardData card)
        {
            string area = AreaName(card);
            switch (effect)
            {
                case DamageEffect damage: return $"{damage.Amount} damage: {area}";
                case HealEffect heal: return card.Target.Kind == TargetKind.FriendlyUnit
                    ? $"On summon heals {heal.Amount} to your unit"
                    : $"Heals {heal.Amount}: {area}";
                case StunEffect _: return $"Stun: {area}";
                case AttackBuffEffect buff: return $"+{buff.Amount} attack to a unit (not general), until battle end";
                case SummonEffect summon: return $"Summons up to {summon.Count} minions {summon.Stats.Attack}/{summon.Stats.MaxHp} around";
                default: return effect.GetType().Name;
            }
        }

        private static string AreaName(CardData card)
        {
            switch (card.Area)
            {
                case PointShape _: return "cell";
                case RowShape _: return "whole row";
                case ColumnShape _: return "whole column";
                case DiagonalShape _: return "diagonal";
                case SquareShape square: return square.Radius == 1 ? "3x3" : $"{square.Radius * 2 + 1}x{square.Radius * 2 + 1}";
                case WholeBoardShape _: return "whole board";
                case CrossShape _: return "cross";
                default: return "area";
            }
        }
    }
}
