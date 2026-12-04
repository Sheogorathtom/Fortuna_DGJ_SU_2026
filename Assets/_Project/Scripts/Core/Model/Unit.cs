namespace Fortuna.Core
{
    /// <summary>
    /// Юнит на доске. Публично только читается; меняют его команды и системы ядра (internal).
    /// </summary>
    public sealed class Unit
    {
        public UnitId Id { get; }
        public PlayerId Owner { get; }
        public UnitStats Stats { get; }

        public string DefinitionId => Stats.DefinitionId;
        public bool IsGeneral => Stats.IsGeneral;

        // Текущие значения отделены от Stats: на них позже лягут баффы и урон.
        public int MaxHp { get; internal set; }
        public int Hp { get; internal set; }
        public int Attack { get; internal set; }
        public int MoveRange { get; internal set; }

        public GridPos Position { get; internal set; }

        public bool HasMoved { get; private set; }
        public bool HasAttacked { get; private set; }

        /// <summary>Только что призван: не ходит и не атакует до начала следующего хода владельца.</summary>
        public bool IsSummoningSick { get; private set; }

        /// <summary>Сколько ещё своих ходов юнит пропускает из-за стана (0 — не оглушён). См. StunRules.</summary>
        public int StunnedTurns { get; internal set; }

        public bool IsStunned => StunnedTurns > 0;

        public bool IsAlive => Hp > 0;

        /// <summary>Одно движение за ход; после атаки двигаться нельзя. Оглушённый не ходит.</summary>
        public bool CanMove => IsAlive && !IsSummoningSick && !IsStunned && !HasMoved && !HasAttacked;

        /// <summary>Одна атака за ход; атаковать можно и без движения. Оглушённый не атакует (но отвечает).</summary>
        public bool CanAttack => IsAlive && !IsSummoningSick && !IsStunned && !HasAttacked;

        internal Unit(UnitId id, PlayerId owner, UnitStats stats, GridPos position, bool summoningSick)
        {
            Id = id;
            Owner = owner;
            Stats = stats;
            MaxHp = stats.MaxHp;
            Hp = stats.MaxHp;
            Attack = stats.Attack;
            MoveRange = stats.MoveRange;
            Position = position;
            IsSummoningSick = summoningSick;
        }

        /// <summary>Снимает HP (не ниже 0). Юнит с 0 HP убирает StateChecks после завершения действия.</summary>
        internal void TakeDamage(int amount)
        {
            if (amount <= 0) return;
            Hp = amount >= Hp ? 0 : Hp - amount;
        }

        /// <summary>
        /// Лечит, но не выше MaxHp (с оверхилом — не выше MaxHp + overhealCap, кроме генералов).
        /// Возвращает, сколько HP реально восстановлено.
        /// </summary>
        internal int Heal(int amount, int overhealCap = 0)
        {
            if (amount <= 0 || !IsAlive) return 0;
            int ceiling = IsGeneral ? MaxHp : MaxHp + overhealCap;
            int healed = System.Math.Max(0, System.Math.Min(amount, ceiling - Hp));
            Hp += healed;
            return healed;
        }

        internal void MarkMoved() => HasMoved = true;
        internal void MarkAttacked() => HasAttacked = true;

        internal void RefreshForNewTurn()
        {
            HasMoved = false;
            HasAttacked = false;
            IsSummoningSick = false;
        }

        internal Unit Clone()
        {
            var copy = new Unit(Id, Owner, Stats, Position, IsSummoningSick)
            {
                MaxHp = MaxHp,
                Hp = Hp,
                Attack = Attack,
                MoveRange = MoveRange,
                StunnedTurns = StunnedTurns,
            };
            copy.HasMoved = HasMoved;
            copy.HasAttacked = HasAttacked;
            return copy;
        }

        public override string ToString() => $"{DefinitionId}{Id} [{Owner}] {Hp}/{MaxHp} at {Position}";
    }
}
