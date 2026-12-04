using Fortuna.Core.Cards;

namespace Fortuna.Core.Events
{
    /// <summary>
    /// Карта пришла в руку. Ядро знает все карты; что показывать про руку бота — решает View.
    /// </summary>
    public sealed class CardDrawn : IGameEvent
    {
        public PlayerId Player { get; }
        public CardInstanceId CardId { get; }
        public string DefinitionId { get; }

        public CardDrawn(PlayerId player, CardInstanceId cardId, string definitionId)
        {
            Player = player;
            CardId = cardId;
            DefinitionId = definitionId;
        }

        public override string ToString() => $"CardDrawn {Player} {DefinitionId}{CardId}";
    }

    /// <summary>Рука была полна — взятая карта сгорела.</summary>
    public sealed class CardBurned : IGameEvent
    {
        public PlayerId Player { get; }
        public CardInstanceId CardId { get; }
        public string DefinitionId { get; }

        public CardBurned(PlayerId player, CardInstanceId cardId, string definitionId)
        {
            Player = player;
            CardId = cardId;
            DefinitionId = definitionId;
        }

        public override string ToString() => $"CardBurned {Player} {DefinitionId}{CardId}";
    }

    /// <summary>Колода пуста — карту взять нельзя (за этим следует UnitDamaged генерала).</summary>
    public sealed class CardDrawFailed : IGameEvent
    {
        public PlayerId Player { get; }

        public CardDrawFailed(PlayerId player) => Player = player;

        public override string ToString() => $"CardDrawFailed {Player}";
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

    public sealed class CardReplaced : IGameEvent
    {
        public PlayerId Player { get; }
        public CardInstanceId ReturnedCardId { get; }
        public CardInstanceId DrawnCardId { get; }
        public string DrawnDefinitionId { get; }
        /// <summary>Позиция в руке: новая карта встаёт на место старой.</summary>
        public int HandIndex { get; }

        public CardReplaced(PlayerId player, CardInstanceId returnedCardId, CardInstanceId drawnCardId, string drawnDefinitionId, int handIndex)
        {
            Player = player;
            ReturnedCardId = returnedCardId;
            DrawnCardId = drawnCardId;
            DrawnDefinitionId = drawnDefinitionId;
            HandIndex = handIndex;
        }

        public override string ToString() => $"CardReplaced {Player} {ReturnedCardId} -> {DrawnDefinitionId}{DrawnCardId}";
    }
}
