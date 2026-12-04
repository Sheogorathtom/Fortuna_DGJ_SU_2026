using System.Collections.Generic;

namespace Fortuna.Core.Events
{
    /// <summary>
    /// Факт, который уже произошёл в ядре. View проигрывает события по очереди (анимации),
    /// бот и логи могут их читать. События неизменяемы и не ссылаются на живые объекты состояния.
    /// </summary>
    public interface IGameEvent { }

    public sealed class UnitSpawned : IGameEvent
    {
        public UnitId UnitId { get; }
        public PlayerId Owner { get; }
        public string DefinitionId { get; }
        public GridPos Position { get; }
        public int Hp { get; }
        public int Attack { get; }

        public UnitSpawned(UnitId unitId, PlayerId owner, string definitionId, GridPos position, int hp, int attack)
        {
            UnitId = unitId;
            Owner = owner;
            DefinitionId = definitionId;
            Position = position;
            Hp = hp;
            Attack = attack;
        }

        public override string ToString() => $"UnitSpawned {DefinitionId}{UnitId} [{Owner}] at {Position}";
    }

    public sealed class UnitMoved : IGameEvent
    {
        public UnitId UnitId { get; }
        public GridPos From { get; }
        public GridPos To { get; }

        /// <summary>Клетки по порядку, без стартовой, последняя == To. View ведёт юнита по ним — без телепортации.</summary>
        public IReadOnlyList<GridPos> Path { get; }

        public UnitMoved(UnitId unitId, GridPos from, GridPos to, IReadOnlyList<GridPos> path)
        {
            UnitId = unitId;
            From = from;
            To = to;
            Path = path;
        }

        public override string ToString() => $"UnitMoved {UnitId} {From} -> {To}";
    }

    /// <summary>Начало атаки (для анимации удара). Урон приходит следующими событиями UnitDamaged.</summary>
    public sealed class UnitAttacked : IGameEvent
    {
        public UnitId AttackerId { get; }
        public UnitId TargetId { get; }
        public GridPos AttackerPosition { get; }
        public GridPos TargetPosition { get; }

        public UnitAttacked(UnitId attackerId, UnitId targetId, GridPos attackerPosition, GridPos targetPosition)
        {
            AttackerId = attackerId;
            TargetId = targetId;
            AttackerPosition = attackerPosition;
            TargetPosition = targetPosition;
        }

        public override string ToString() => $"UnitAttacked {AttackerId} -> {TargetId}";
    }

    public sealed class UnitDamaged : IGameEvent
    {
        public UnitId UnitId { get; }
        /// <summary>Кто нанёс урон; UnitId.None — способность без юнита-источника.</summary>
        public UnitId SourceId { get; }
        public int Amount { get; }
        public int HpAfter { get; }

        public UnitDamaged(UnitId unitId, UnitId sourceId, int amount, int hpAfter)
        {
            UnitId = unitId;
            SourceId = sourceId;
            Amount = amount;
            HpAfter = hpAfter;
        }

        public override string ToString() => $"UnitDamaged {UnitId} -{Amount} (hp {HpAfter}) from {SourceId}";
    }

    public sealed class UnitHealed : IGameEvent
    {
        public UnitId UnitId { get; }
        public UnitId SourceId { get; }
        /// <summary>Сколько HP реально восстановлено (0, если HP уже было полным).</summary>
        public int Amount { get; }
        public int HpAfter { get; }

        public UnitHealed(UnitId unitId, UnitId sourceId, int amount, int hpAfter)
        {
            UnitId = unitId;
            SourceId = sourceId;
            Amount = amount;
            HpAfter = hpAfter;
        }

        public override string ToString() => $"UnitHealed {UnitId} +{Amount} (hp {HpAfter})";
    }

    /// <summary>Атака юнита изменилась (баф). Delta — на сколько, AttackAfter — итог.</summary>
    public sealed class UnitAttackChanged : IGameEvent
    {
        public UnitId UnitId { get; }
        public int Delta { get; }
        public int AttackAfter { get; }

        public UnitAttackChanged(UnitId unitId, int delta, int attackAfter)
        {
            UnitId = unitId;
            Delta = delta;
            AttackAfter = attackAfter;
        }

        public override string ToString() => $"UnitAttackChanged {UnitId} {Delta:+#;-#;0} (atk {AttackAfter})";
    }

    /// <summary>Юнит оглушён на Turns своих ходов (включая текущий, если оглушён в свой ход).</summary>
    public sealed class UnitStunned : IGameEvent
    {
        public UnitId UnitId { get; }
        public UnitId SourceId { get; }
        public int Turns { get; }

        public UnitStunned(UnitId unitId, UnitId sourceId, int turns)
        {
            UnitId = unitId;
            SourceId = sourceId;
            Turns = turns;
        }

        public override string ToString() => $"UnitStunned {UnitId} for {Turns}";
    }

    /// <summary>Стан снят (в конце хода владельца).</summary>
    public sealed class UnitStunEnded : IGameEvent
    {
        public UnitId UnitId { get; }

        public UnitStunEnded(UnitId unitId) => UnitId = unitId;

        public override string ToString() => $"UnitStunEnded {UnitId}";
    }

    public sealed class UnitDied : IGameEvent
    {
        public UnitId UnitId { get; }
        public PlayerId Owner { get; }
        public GridPos Position { get; }
        public bool WasGeneral { get; }

        public UnitDied(UnitId unitId, PlayerId owner, GridPos position, bool wasGeneral)
        {
            UnitId = unitId;
            Owner = owner;
            Position = position;
            WasGeneral = wasGeneral;
        }

        public override string ToString() => $"UnitDied {UnitId} [{Owner}] at {Position}";
    }

    /// <summary>Почему бой окончен.</summary>
    public enum BattleEndReason
    {
        /// <summary>Пал генерал (или оба сразу — ничья).</summary>
        GeneralKilled,
        /// <summary>Сыгран последний ход лимита: победа по HP генерала, поровну — ничья.</summary>
        TurnLimit,
    }

    /// <summary>Матч окончен. Winner == null — ничья.</summary>
    public sealed class GameOver : IGameEvent
    {
        public PlayerId? Winner { get; }
        public BattleEndReason Reason { get; }

        public GameOver(PlayerId? winner, BattleEndReason reason = BattleEndReason.GeneralKilled)
        {
            Winner = winner;
            Reason = reason;
        }

        public override string ToString() => (Winner.HasValue ? $"GameOver winner {Winner}" : "GameOver draw") + $" ({Reason})";
    }

    public sealed class TurnStarted : IGameEvent
    {
        public PlayerId Player { get; }
        public int TurnNumber { get; }

        public TurnStarted(PlayerId player, int turnNumber)
        {
            Player = player;
            TurnNumber = turnNumber;
        }

        public override string ToString() => $"TurnStarted #{TurnNumber} {Player}";
    }

    public sealed class TurnEnded : IGameEvent
    {
        public PlayerId Player { get; }

        public TurnEnded(PlayerId player) => Player = player;

        public override string ToString() => $"TurnEnded {Player}";
    }

    public sealed class ManaChanged : IGameEvent
    {
        public PlayerId Player { get; }
        public int Mana { get; }
        public int MaxMana { get; }

        public ManaChanged(PlayerId player, int mana, int maxMana)
        {
            Player = player;
            Mana = mana;
            MaxMana = maxMana;
        }

        public override string ToString() => $"ManaChanged {Player} {Mana}/{MaxMana}";
    }
}
