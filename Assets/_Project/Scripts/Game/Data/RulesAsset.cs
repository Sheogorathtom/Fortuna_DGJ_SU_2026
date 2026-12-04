using System;
using System.Collections.Generic;
using System.Linq;
using Fortuna.Core;
using Fortuna.Core.Cards;
using UnityEngine;

namespace Fortuna.Game.Data
{
    /// <summary>
    /// Правила матча как ассет: размер доски, мана, генерал, рука, состав колоды.
    /// Значения по умолчанию совпадают с GameRules (предложения диздока). Баланс — здесь, без кода.
    /// </summary>
    [CreateAssetMenu(fileName = "Rules", menuName = "Fortuna/Rules")]
    public sealed class RulesAsset : ScriptableObject
    {
        [Header("Доска")]
        [Min(1)] public int BoardWidth = 9;
        [Min(1)] public int BoardHeight = 5;
        public PlayerId FirstPlayer = PlayerId.Right;

        [Header("Мана")]
        [Min(0)] public int FirstPlayerStartingMana = 2;
        [Min(0)] public int SecondPlayerStartingMana = 3;
        [Min(0)] public int ManaGrowthPerTurn = 1;
        [Min(0)] public int MaxMana = 6;

        [Header("Движение")]
        [Min(1)] public int OrthogonalStepCost = 1;
        [Min(1)] public int DiagonalStepCost = 2;
        public bool CanPassThroughAllies = true;
        public bool CanPassThroughEnemies = false;

        [Header("Генерал")]
        [Min(1)] public int GeneralHp = 25;
        [Min(0)] public int GeneralAttack = 2;
        [Min(0)] public int GeneralMoveRange = 3;
        public Vector2Int LeftGeneralStart = new Vector2Int(0, 2);
        public Vector2Int RightGeneralStart = new Vector2Int(8, 2);

        [Header("Карты")]
        public List<DeckSlot> Deck = new List<DeckSlot>();
        [Min(0)] public int StartingHandSize = 5;
        [Min(0)] public int MaxHandSize = 6;
        [Min(0)] public int CardsDrawnPerTurn = 1;
        [Min(0)] public int ReplacesPerTurn = 1;
        [Tooltip("Урон генералу за каждую карту, которую нельзя взять из пустой колоды.")]
        [Min(0)] public int EmptyDeckDamage = 2;

        public GameRules ToRules()
        {
            var defaults = new GameRules();
            var slots = Deck.Where(s => s != null && s.Card != null).ToList();
            var cards = slots.Select(s => s.Card).Distinct().Select(c => c.ToDefinition()).ToList();

            var rules = new GameRules
            {
                BoardWidth = BoardWidth,
                BoardHeight = BoardHeight,
                FirstPlayer = FirstPlayer,
                FirstPlayerStartingMana = FirstPlayerStartingMana,
                SecondPlayerStartingMana = SecondPlayerStartingMana,
                ManaGrowthPerTurn = ManaGrowthPerTurn,
                MaxMana = MaxMana,
                OrthogonalStepCost = OrthogonalStepCost,
                DiagonalStepCost = DiagonalStepCost,
                CanPassThroughAllies = CanPassThroughAllies,
                CanPassThroughEnemies = CanPassThroughEnemies,
                GeneralStats = new UnitStats(defaults.GeneralStats.DefinitionId, GeneralHp, GeneralAttack, GeneralMoveRange, isGeneral: true),
                LeftGeneralStart = new GridPos(LeftGeneralStart.x, LeftGeneralStart.y),
                RightGeneralStart = new GridPos(RightGeneralStart.x, RightGeneralStart.y),
                Cards = new CardCatalog(cards),
                DeckList = slots.Select(s => new DeckEntry(s.Card.Id, s.Count)).ToList(),
                StartingHandSize = StartingHandSize,
                MaxHandSize = MaxHandSize,
                CardsDrawnPerTurn = CardsDrawnPerTurn,
                ReplacesPerTurn = ReplacesPerTurn,
                EmptyDeckDamage = EmptyDeckDamage,
            };
            rules.Validate();
            return rules;
        }
    }

    [Serializable]
    public sealed class DeckSlot
    {
        public CardAsset Card;
        [Min(0)] public int Count = 1;
    }
}
