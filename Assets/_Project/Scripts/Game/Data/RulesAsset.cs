using System;
using System.Collections.Generic;
using System.Linq;
using Fortuna.Core;
using Fortuna.Core.Cards;
using UnityEngine;
using UnityEngine.Serialization;

namespace Fortuna.Game.Data
{
    /// <summary>
    /// Правила боя как ассет: размер доски, мана, движение, генерал и пул карт.
    /// Временный конфиг: на этапе 5 его заменит MatchConfig из GDD (монеты, лимиты, режим аукциона).
    /// </summary>
    [CreateAssetMenu(fileName = "Rules", menuName = "Fortuna/Rules")]
    public sealed class RulesAsset : ScriptableObject
    {
        [Header("Доска")]
        [Min(1)] public int BoardWidth = 9;
        [Min(1)] public int BoardHeight = 5;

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
        [Tooltip("Пул карт боя. Пока нет аукциона, отладочные руки по 7 карт собираются отсюда случайно (Count — вес копий).")]
        [FormerlySerializedAs("Deck")]
        public List<DeckSlot> CardPool = new List<DeckSlot>();

        public GameRules ToRules()
        {
            var defaults = new GameRules();
            var slots = CardPool.Where(s => s != null && s.Card != null).ToList();
            var cards = slots.Select(s => s.Card).Distinct().Select(c => c.ToDefinition()).ToList();

            var rules = new GameRules
            {
                BoardWidth = BoardWidth,
                BoardHeight = BoardHeight,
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
            };
            rules.Validate();
            return rules;
        }

        /// <summary>Отладочная рука: случайные карты из пула с учётом числа копий (пока руки не приходят из аукциона).</summary>
        public List<string> CreateDebugHand(System.Random random, int size)
        {
            var pool = CardPool.Where(s => s != null && s.Card != null)
                .SelectMany(s => Enumerable.Repeat(s.Card.Id, s.Count)).ToList();
            var hand = new List<string>();
            for (int i = 0; i < size && pool.Count > 0; i++)
            {
                int index = random.Next(pool.Count);
                hand.Add(pool[index]);
                pool.RemoveAt(index);
            }
            return hand;
        }
    }

    [Serializable]
    public sealed class DeckSlot
    {
        public CardAsset Card;
        [Min(0)] public int Count = 1;
    }
}
