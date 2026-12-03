using System;
using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Core.Cards;
using Fortuna.Core.Effects;
using UnityEngine;

namespace Fortuna.Game.Data
{
    /// <summary>
    /// Карта как ассет: правится в инспекторе, при старте матча превращается в CardDefinition (POCO ядра).
    /// Новая карта из готовых эффектов = новый ассет (Create → Fortuna → Card), без кода.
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

        [Header("Цель эффектов")]
        public TargetMode TargetMode = TargetMode.None;
        public TargetFilter TargetFilter = TargetFilter.AnyUnit;

        [Header("Эффекты (при розыгрыше / при призыве)")]
        public List<EffectEntry> Effects = new List<EffectEntry>();

        public CardDefinition ToDefinition()
        {
            var target = new TargetRequirement(TargetMode, TargetFilter);
            var effects = Effects.ConvertAll(e => e.ToEffect()).ToArray();
            return Kind == CardKind.Unit
                ? CardDefinition.CreateUnit(Id, DisplayName, ManaCost, new UnitStats(Id, MaxHp, Attack, MoveRange), target, effects)
                : CardDefinition.CreateSpell(Id, DisplayName, ManaCost, target, effects);
        }
    }

    public enum EffectKind
    {
        Damage,
        Heal,
        AreaDamage,
    }

    /// <summary>Эффект в данных. Новый эффект ядра = новое значение EffectKind + ветка в ToEffect.</summary>
    [Serializable]
    public sealed class EffectEntry
    {
        public EffectKind Kind;
        [Min(0)] public int Amount = 2;

        public IEffect ToEffect()
        {
            switch (Kind)
            {
                case EffectKind.Damage: return new DamageEffect(Amount);
                case EffectKind.Heal: return new HealEffect(Amount);
                case EffectKind.AreaDamage: return new AreaDamageEffect(Amount);
                default: throw new ArgumentOutOfRangeException(nameof(Kind), Kind, "Unknown effect kind.");
            }
        }
    }
}
