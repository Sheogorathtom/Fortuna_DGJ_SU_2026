using System;
using System.Collections.Generic;
using Fortuna.Core.Cards;

namespace Fortuna.Core
{
    /// <summary>
    /// Все числа и переключатели правил в одном месте. Код правил читает только отсюда,
    /// поэтому баланс и «предложения» из диздока меняются без правки логики.
    /// Слой Game заполнит это из ScriptableObject.
    /// </summary>
    public sealed class GameRules
    {
        // Доска
        public int BoardWidth { get; set; } = 9;
        public int BoardHeight { get; set; } = 5;

        // Порядок ходов. Предложение диздока: первым ходит бот (он справа).
        public PlayerId FirstPlayer { get; set; } = PlayerId.Right;

        // Мана
        public int FirstPlayerStartingMana { get; set; } = 2;
        public int SecondPlayerStartingMana { get; set; } = 3;
        public int ManaGrowthPerTurn { get; set; } = 1;
        public int MaxMana { get; set; } = 6;

        // Движение: диагональный шаг стоит 2 очка движения.
        public int OrthogonalStepCost { get; set; } = 1;
        public int DiagonalStepCost { get; set; } = 2;

        // Предложение диздока: сквозь своих можно, сквозь врагов нельзя.
        public bool CanPassThroughAllies { get; set; } = true;
        public bool CanPassThroughEnemies { get; set; } = false;

        // Генерал
        public UnitStats GeneralStats { get; set; } = new UnitStats("general", maxHp: 25, attack: 2, moveRange: 3, isGeneral: true);

        // Предложение диздока: средний ряд, крайние колонки.
        public GridPos LeftGeneralStart { get; set; } = new GridPos(0, 2);
        public GridPos RightGeneralStart { get; set; } = new GridPos(8, 2);

        // Карты
        public CardCatalog Cards { get; set; } = DefaultCards.CreateCatalog();
        public IReadOnlyList<DeckEntry> DeckList { get; set; } = DefaultCards.CreateDeckList();
        public int StartingHandSize { get; set; } = 5;
        public int MaxHandSize { get; set; } = 6;
        public int CardsDrawnPerTurn { get; set; } = 1;
        public int ReplacesPerTurn { get; set; } = 1;

        /// <summary>Урон генералу за каждую карту, которую нельзя взять из пустой колоды.</summary>
        public int EmptyDeckDamage { get; set; } = 2;

        public GridPos GetGeneralStart(PlayerId player) =>
            player == PlayerId.Left ? LeftGeneralStart : RightGeneralStart;

        public int GetStartingMana(PlayerId player) =>
            player == FirstPlayer ? FirstPlayerStartingMana : SecondPlayerStartingMana;

        public int GetStepCost(GridPos direction) =>
            direction.IsDiagonalStep ? DiagonalStepCost : OrthogonalStepCost;

        /// <summary>Бросает исключение, если настройки противоречивы (ловим ошибки конфига сразу при старте матча).</summary>
        public void Validate()
        {
            if (BoardWidth <= 0 || BoardHeight <= 0) throw new InvalidOperationException("Board size must be positive.");
            if (MaxMana < 0) throw new InvalidOperationException("MaxMana must be >= 0.");
            if (FirstPlayerStartingMana > MaxMana || SecondPlayerStartingMana > MaxMana)
                throw new InvalidOperationException("Starting mana cannot exceed MaxMana.");
            if (OrthogonalStepCost <= 0 || DiagonalStepCost <= 0) throw new InvalidOperationException("Step costs must be positive.");
            if (GeneralStats == null || !GeneralStats.IsGeneral) throw new InvalidOperationException("GeneralStats must describe a general.");
            if (LeftGeneralStart == RightGeneralStart) throw new InvalidOperationException("Generals cannot share a start cell.");
            var board = new Board(BoardWidth, BoardHeight);
            if (!board.IsInside(LeftGeneralStart) || !board.IsInside(RightGeneralStart))
                throw new InvalidOperationException("General start cells must be on the board.");
            if (Cards == null || DeckList == null) throw new InvalidOperationException("Cards and DeckList are required.");
            foreach (var entry in DeckList)
                if (!Cards.TryGet(entry.CardId, out _))
                    throw new InvalidOperationException($"Deck card '{entry.CardId}' is missing from the catalog.");
            if (StartingHandSize < 0 || StartingHandSize > MaxHandSize)
                throw new InvalidOperationException("StartingHandSize must be within 0..MaxHandSize.");
            if (CardsDrawnPerTurn < 0 || ReplacesPerTurn < 0 || EmptyDeckDamage < 0)
                throw new InvalidOperationException("Card counters must be >= 0.");
        }
    }
}
