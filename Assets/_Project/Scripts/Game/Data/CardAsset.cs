using System;
using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Core.Cards;
using Fortuna.Core.Effects;
using Fortuna.Core.Shapes;
using UnityEngine;

namespace Fortuna.Game.Data
{
    /// <summary>
    /// Карта как ассет: правится в инспекторе, при старте боя превращается в CardDefinition (POCO ядра).
    /// Новая карта из готовых форм и эффектов = новый ассет (Create → Fortuna → Card), без кода.
    /// На этапе 5 станет CardDefinition-ассетом из GDD; поля останутся те же.
    /// </summary>
    [CreateAssetMenu(fileName = "Card", menuName = "Fortuna/Card")]
    public sealed class CardAsset : ScriptableObject
    {
        [Tooltip("Уникальный id. По нему VisualConfig подбирает модель юнита.")]
        public string Id = "new-card";
        public string DisplayName = "Новая карта";
        [Min(0)] public int ManaCost = 1;
        public CardKind Kind = CardKind.Unit;

        [Header("Юнит (только для Kind = Unit)")]
        [Min(1)] public int MaxHp = 3;
        [Min(0)] public int Attack = 2;
        [Min(0)] public int MoveRange = 2;

        [Header("Цель и форма")]
        [Tooltip("Cell — любая клетка; FriendlyUnit — свой юнит (Хилер); None — от клетки призыва или всё поле.")]
        public TargetKind Target = TargetKind.None;
        [Tooltip("Область, к клеткам которой применяются эффекты. None — эффектов нет.")]
        public ShapeKind Shape = ShapeKind.None;

        [Header("Эффекты (при розыгрыше / при призыве)")]
        public List<EffectEntry> Effects = new List<EffectEntry>();

        public CardDefinition ToDefinition()
        {
            var target = TargetRequirement.Of(Target);
            var area = ShapeFactory.Create(Shape);
            var effects = Effects.ConvertAll(e => e.ToEffect()).ToArray();
            return Kind == CardKind.Unit
                ? CardDefinition.CreateUnit(Id, DisplayName, ManaCost, new UnitStats(Id, MaxHp, Attack, MoveRange), target, area, effects)
                : CardDefinition.CreateSpell(Id, DisplayName, ManaCost, target, area, effects);
        }
    }

    /// <summary>Форма в данных. Новая форма ядра = новое значение + ветка в ShapeFactory.</summary>
    public enum ShapeKind
    {
        None,
        Point,
        Row,
        Column,
        Diagonal,
        Square3x3,
        WholeBoard,
        Cross,
    }

    public static class ShapeFactory
    {
        public static IAreaShape Create(ShapeKind kind)
        {
            switch (kind)
            {
                case ShapeKind.None: return null;
                case ShapeKind.Point: return new PointShape();
                case ShapeKind.Row: return new RowShape();
                case ShapeKind.Column: return new ColumnShape();
                case ShapeKind.Diagonal: return new DiagonalShape();
                case ShapeKind.Square3x3: return new SquareShape(1);
                case ShapeKind.WholeBoard: return new WholeBoardShape();
                case ShapeKind.Cross: return new CrossShape();
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown shape kind.");
            }
        }
    }

    public enum EffectKind
    {
        Damage,
        Heal,
        Stun,
        Summon,
    }

    /// <summary>Эффект в данных. Новый эффект ядра = новое значение EffectKind + ветка в ToEffect.</summary>
    [Serializable]
    public sealed class EffectEntry
    {
        public EffectKind Kind;
        [Tooltip("Урон / лечение; для стана — сколько своих ходов пропускает цель.")]
        [Min(0)] public int Amount = 2;

        [Header("Только для Summon")]
        public string SummonId = "mage-minion";
        [Min(1)] public int SummonHp = 1;
        [Min(0)] public int SummonAttack = 1;
        [Min(0)] public int SummonMoveRange = 2;
        public bool SummonActsImmediately = true;

        public IEffect ToEffect()
        {
            switch (Kind)
            {
                case EffectKind.Damage: return new DamageEffect(Amount);
                case EffectKind.Heal: return new HealEffect(Amount);
                case EffectKind.Stun: return new StunEffect(Amount);
                case EffectKind.Summon:
                    return new SummonEffect(new UnitStats(SummonId, SummonHp, SummonAttack, SummonMoveRange), SummonActsImmediately);
                default: throw new ArgumentOutOfRangeException(nameof(Kind), Kind, "Unknown effect kind.");
            }
        }
    }
}
