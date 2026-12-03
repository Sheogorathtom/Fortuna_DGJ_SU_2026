using System;

namespace Fortuna.Core
{
    /// <summary>
    /// Неизменяемый «шаблон» юнита: базовые цифры. Позже собирается из CardDefinition (ScriptableObject).
    /// DefinitionId нужен View, чтобы выбрать модель ("general", "minion", "healer").
    /// </summary>
    public sealed class UnitStats
    {
        public string DefinitionId { get; }
        public int MaxHp { get; }
        public int Attack { get; }
        public int MoveRange { get; }
        public bool IsGeneral { get; }

        public UnitStats(string definitionId, int maxHp, int attack, int moveRange, bool isGeneral = false)
        {
            if (string.IsNullOrEmpty(definitionId)) throw new ArgumentException("DefinitionId is required.", nameof(definitionId));
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            if (attack < 0) throw new ArgumentOutOfRangeException(nameof(attack));
            if (moveRange < 0) throw new ArgumentOutOfRangeException(nameof(moveRange));

            DefinitionId = definitionId;
            MaxHp = maxHp;
            Attack = attack;
            MoveRange = moveRange;
            IsGeneral = isGeneral;
        }
    }
}
