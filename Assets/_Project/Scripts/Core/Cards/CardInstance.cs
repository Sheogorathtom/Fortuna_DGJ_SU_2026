using System;

namespace Fortuna.Core.Cards
{
    /// <summary>Идентификатор конкретной карты в колоде/руке (две карты «Удар» — разные экземпляры).</summary>
    public readonly struct CardInstanceId : IEquatable<CardInstanceId>
    {
        public static readonly CardInstanceId None = new CardInstanceId(0);

        public readonly int Value;

        public CardInstanceId(int value) => Value = value;

        public bool IsNone => Value == 0;

        public bool Equals(CardInstanceId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is CardInstanceId other && Equals(other);
        public override int GetHashCode() => Value;
        public static bool operator ==(CardInstanceId a, CardInstanceId b) => a.Value == b.Value;
        public static bool operator !=(CardInstanceId a, CardInstanceId b) => a.Value != b.Value;
        public override string ToString() => $"Card#{Value}";
    }

    /// <summary>Экземпляр карты. Неизменяемый, поэтому при копировании состояния его можно разделять.</summary>
    public sealed class CardInstance
    {
        public CardInstanceId Id { get; }
        public CardDefinition Definition { get; }

        internal CardInstance(CardInstanceId id, CardDefinition definition)
        {
            Id = id;
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        }

        public override string ToString() => $"{Definition.Id}{Id}";
    }
}
