using System.Collections.Generic;
using Fortuna.Core.Effects;
using Fortuna.Core.Shapes;

namespace Fortuna.Core.Cards
{
    public static class CardIds
    {
        // Юниты
        public const string Minion = "minion";
        public const string Healer = "healer";
        public const string Mage = "mage";
        /// <summary>Миньон мага — не карта, только юнит (id модели во View).</summary>
        public const string MageMinion = "mage-minion";

        // Пул способностей
        public const string FireballPoint = "fireball-point";
        public const string FireballColumn = "fireball-column";
        public const string FireballSquare = "fireball-square";
        public const string HealPoint = "heal-point";
        public const string HealDiagonal = "heal-diagonal";
        public const string HealBoard = "heal-board";
        public const string StunPoint = "stun-point";
        public const string StunRow = "stun-row";
        public const string StunSquare = "stun-square";
        public const string BuffAttack2 = "buff-attack-2";
        public const string BuffAttack3 = "buff-attack-3";

        public static readonly IReadOnlyList<string> Units = new[] { Minion, Healer, Mage };

        public static readonly IReadOnlyList<string> Abilities = new[]
        {
            FireballPoint, FireballColumn, FireballSquare,
            HealPoint, HealDiagonal, HealBoard,
            StunPoint, StunRow, StunSquare,
            BuffAttack2, BuffAttack3,
        };
    }

    /// <summary>
    /// Карты из GDD §4 (юниты и пул способностей) с правками итерации 2: урон и лечение по области 3 / 2 / 1 (§2.5), баф атаки (§2.4) — значения по умолчанию для тестов и запуска без ассетов.
    /// В игре их задают ассеты в Inspector; код правил от этих чисел не зависит.
    /// </summary>
    public static class DefaultCards
    {
        public static readonly UnitStats MageMinionStats = new UnitStats(CardIds.MageMinion, maxHp: 1, attack: 1, moveRange: 2);

        public static CardCatalog CreateCatalog() => new CardCatalog(new[]
        {
            CardData.CreateUnit(CardIds.Minion, "Minion", manaCost: 3,
                new UnitStats(CardIds.Minion, maxHp: 3, attack: 4, moveRange: 2)),

            CardData.CreateUnit(CardIds.Healer, "Healer", manaCost: 4,
                new UnitStats(CardIds.Healer, maxHp: 3, attack: 2, moveRange: 2),
                TargetRequirement.FriendlyUnit, new PointShape(),
                new HealEffect(2)),

            CardData.CreateUnit(CardIds.Mage, "Mage", manaCost: 5,
                new UnitStats(CardIds.Mage, maxHp: 1, attack: 4, moveRange: 2),
                TargetRequirement.None, new CrossShape(),
                new SummonEffect(MageMinionStats, actsImmediately: true)),

            CardData.CreateSpell(CardIds.FireballPoint, "Fireball: point", 2, TargetRequirement.AnyCell, new PointShape(), new DamageEffect(3)),
            CardData.CreateSpell(CardIds.FireballColumn, "Fireball: column", 3, TargetRequirement.AnyCell, new ColumnShape(), new DamageEffect(2)),
            CardData.CreateSpell(CardIds.FireballSquare, "Fireball: 3x3", 4, TargetRequirement.AnyCell, new SquareShape(1), new DamageEffect(2)),

            CardData.CreateSpell(CardIds.HealPoint, "Heal: point", 2, TargetRequirement.AnyCell, new PointShape(), new HealEffect(3)),
            CardData.CreateSpell(CardIds.HealDiagonal, "Heal: diagonal", 3, TargetRequirement.AnyCell, new DiagonalShape(), new HealEffect(2)),
            CardData.CreateSpell(CardIds.HealBoard, "Heal: whole board", 4, TargetRequirement.None, new WholeBoardShape(), new HealEffect(1)),

            CardData.CreateSpell(CardIds.StunPoint, "Stun: point", 2, TargetRequirement.AnyCell, new PointShape(), new StunEffect(1)),
            CardData.CreateSpell(CardIds.StunRow, "Stun: row", 3, TargetRequirement.AnyCell, new RowShape(), new StunEffect(1)),
            CardData.CreateSpell(CardIds.StunSquare, "Stun: 3x3", 4, TargetRequirement.AnyCell, new SquareShape(1), new StunEffect(1)),

            CardData.CreateSpell(CardIds.BuffAttack2, "Buff: +2 attack", 2, TargetRequirement.NonGeneralUnit, new PointShape(), new AttackBuffEffect(2)),
            CardData.CreateSpell(CardIds.BuffAttack3, "Buff: +3 attack", 3, TargetRequirement.NonGeneralUnit, new PointShape(), new AttackBuffEffect(3)),
        });

        /// <summary>Пример руки из 7 карт (3 юнита + 4 способности) для тестов и отладки, пока руки не приходят из аукциона.</summary>
        public static IReadOnlyList<string> CreateSampleHand() => new[]
        {
            CardIds.Minion, CardIds.Healer, CardIds.Mage,
            CardIds.FireballPoint, CardIds.HealDiagonal, CardIds.StunRow, CardIds.FireballSquare,
        };
    }
}
