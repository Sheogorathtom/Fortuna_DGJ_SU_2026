using Fortuna.Core.Cards;

namespace Fortuna.Core.Events
{
    /// <summary>
    /// Карта выдана в руку на старте боя (руки приходят из аукциона, добора в бою нет).
    /// Карты обеих сторон открыты: по GDD карты соперника можно посмотреть.
    /// </summary>
    public sealed class CardDealt : IGameEvent
    {
        public PlayerId Player { get; }
        public CardInstanceId CardId { get; }
        public string DefinitionId { get; }

        public CardDealt(PlayerId player, CardInstanceId cardId, string definitionId)
        {
            Player = player;
            CardId = cardId;
            DefinitionId = definitionId;
        }

        public override string ToString() => $"CardDealt {Player} {DefinitionId}{CardId}";
    }

    public sealed class CardPlayed : IGameEvent
    {
        public PlayerId Player { get; }
        public CardInstanceId CardId { get; }
        public string DefinitionId { get; }
        public int ManaCost { get; }
        /// <summary>Клетка призыва; null для способностей.</summary>
        public GridPos? Placement { get; }
        /// <summary>Выбранная цель; UnitId.None — без цели.</summary>
        public UnitId TargetId { get; }

        public CardPlayed(PlayerId player, CardInstanceId cardId, string definitionId, int manaCost, GridPos? placement, UnitId targetId)
        {
            Player = player;
            CardId = cardId;
            DefinitionId = definitionId;
            ManaCost = manaCost;
            Placement = placement;
            TargetId = targetId;
        }

        public override string ToString() => $"CardPlayed {Player} {DefinitionId}{CardId} cost {ManaCost}";
    }
}
