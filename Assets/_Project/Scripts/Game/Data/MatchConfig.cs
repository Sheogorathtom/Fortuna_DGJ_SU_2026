using System;
using System.Collections.Generic;
using System.Linq;
using Fortuna.AI;
using Fortuna.Core;
using Fortuna.Core.Auction;
using Fortuna.Core.Cards;
using Fortuna.Core.Match;
using UnityEngine;

namespace Fortuna.Game.Data
{
    /// <summary>
    /// Все числа матча в инспекторе (GDD): победы, кто первый, монеты, лимиты и режим аукциона,
    /// юниты и пул способностей, доска, мана, движение, генерал, веса ботов.
    /// В ядро уходит как POCO (MatchRules / AuctionRules / GameRules) — ядро про ассеты не знает.
    /// </summary>
    [CreateAssetMenu(fileName = "MatchConfig", menuName = "Fortuna/Match Config")]
    public sealed class MatchConfig : ScriptableObject
    {
        [Header("Матч")]
        [Min(1)] public int WinsNeeded = 2;
        [Tooltip("Кто первым открывает лот и ходит в раунде 1 (дальше чередуется по раундам). Left — игрок.")]
        public PlayerId Round1First = PlayerId.Left;

        [Header("Аукцион")]
        [Tooltip("Свободный — любые 7 карт; ограниченный — UnitsPerPlayer юнитов + AbilitiesPerPlayer способностей.")]
        public AuctionMode AuctionMode = AuctionMode.Free;
        [Min(0)] public int StartingCoins = 20;
        [Min(1)] public int CardsPerPlayer = 7;
        [Min(1)] public int MinOpeningBid = 1;
        [Tooltip("Только для ограниченного режима.")]
        [Min(0)] public int UnitsPerPlayer = 3;
        [Tooltip("Только для ограниченного режима.")]
        [Min(0)] public int AbilitiesPerPlayer = 4;

        [Header("Карты аукциона")]
        [Tooltip("Типы юнитов; каждый попадает в аукцион CopiesPerUnit раз.")]
        public List<CardDefinition> Units = new List<CardDefinition>();
        [Min(1)] public int CopiesPerUnit = 2;
        public AbilityPool AbilityPool;
        [Tooltip("Сколько разных способностей из пула попадает в один аукцион.")]
        [Min(0)] public int AbilitiesPerAuction = 8;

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

        [Header("Рука в бою")]
        [Tooltip("Сколько карт на руках. Недостающие добираются случайно из своих купленных карт в начале своего хода; сыгранная карта сразу возвращается в колоду.")]
        [Min(1)] public int HandSize = 4;

        [Header("Лимит ходов боя")]
        [Tooltip("Выключено — бой без лимита ходов. Включено — после последнего хода побеждает генерал с большим HP, поровну — ничья.")]
        public bool TurnLimitEnabled = false;
        [Tooltip("Сколько ходов в бою (общий счёт: ход 1 — первый игрок, ход 2 — второй…). Работает, только если лимит включён.")]
        [Min(1)] public int TurnLimit = 30;

        [Header("Генерал")]
        [Min(1)] public int GeneralHp = 25;
        [Min(0)] public int GeneralAttack = 2;
        [Min(0)] public int GeneralMoveRange = 3;
        public Vector2Int LeftGeneralStart = new Vector2Int(0, 2);
        public Vector2Int RightGeneralStart = new Vector2Int(8, 2);

        [Header("Боты")]
        public AuctionBidderWeights AuctionBot = new AuctionBidderWeights();
        public BotWeights BattleBot = new BotWeights();

        [Header("Механики FIXES_v2")]
        [Tooltip("Classic — всё новое выключено (как раньше); Experimental — всё включено; Custom — галочки ниже по отдельности. Читается при старте матча.")]
        public MechanicsProfile Profile = MechanicsProfile.Classic2;
        public ExperimentalSettings Experimental = new ExperimentalSettings();

        [Header("Лог партии (FIXES_v2 §10)")]
        [Tooltip("Писать лог каждой катки: в редакторе MatchLogs/ в корне проекта, в сборке — persistentDataPath/MatchLogs.")]
        public bool LogEnabled = true;
        [Tooltip("Цель по времени аукциона (мин) — в логе отметка, если вышли за неё.")]
        [Min(0f)] public float AuctionTargetMinutes = 3f;
        [Tooltip("Цель по времени боя (мин).")]
        [Min(0f)] public float BattleTargetMinutes = 6f;
        [Tooltip("Максимум боя (мин).")]
        [Min(0f)] public float BattleMaxMinutes = 8f;

        public IEnumerable<CardDefinition> AbilityCards =>
            AbilityPool != null ? AbilityPool.Abilities.Where(c => c != null) : Enumerable.Empty<CardDefinition>();

        public IEnumerable<CardDefinition> AllCards => Units.Where(c => c != null).Concat(AbilityCards).Distinct();

        public MatchRules ToMatchRules()
        {
            var rules = new MatchRules
            {
                WinsNeeded = WinsNeeded,
                Round1First = Round1First,
                Auction = ToAuctionRules(),
                Battle = ToBattleRules(),
                Experimental = ToExperimentalRules(),
            };
            rules.Validate();
            return rules;
        }

        public AuctionRules ToAuctionRules() => new AuctionRules
        {
            Mode = AuctionMode,
            StartingCoins = StartingCoins,
            CardsPerPlayer = CardsPerPlayer,
            MinOpeningBid = MinOpeningBid,
            UnitsPerPlayer = UnitsPerPlayer,
            AbilitiesPerPlayer = AbilitiesPerPlayer,
            UnitTypes = Units.Where(c => c != null).Select(c => c.Id).Distinct().ToList(),
            CopiesPerUnit = CopiesPerUnit,
            AbilityPool = AbilityCards.Select(c => c.Id).Distinct().ToList(),
            AbilitiesPerAuction = AbilitiesPerAuction,
        };

        public GameRules ToBattleRules()
        {
            var defaults = new GameRules();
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
                TurnLimit = TurnLimitEnabled ? TurnLimit : 0,
                HandSize = HandSize,
                Experimental = ToExperimentalRules(),
                GeneralStats = new UnitStats(defaults.GeneralStats.DefinitionId, GeneralHp, GeneralAttack, GeneralMoveRange, isGeneral: true),
                LeftGeneralStart = new GridPos(LeftGeneralStart.x, LeftGeneralStart.y),
                RightGeneralStart = new GridPos(RightGeneralStart.x, RightGeneralStart.y),
                Cards = new CardCatalog(AllCards.Select(c => c.ToData())),
            };
            rules.Validate();
            return rules;
        }

        /// <summary>Механики FIXES_v2 с учётом профиля.</summary>
        public ExperimentalRules ToExperimentalRules() => (Experimental ?? new ExperimentalSettings()).ToRules(Profile);

        /// <summary>Каталог карт ядра (для бота аукциона и описаний).</summary>
        public CardCatalog CreateCatalog() => new CardCatalog(AllCards.Select(c => c.ToData()));

        /// <summary>Проверка в инспекторе: ошибки конфига видны сразу, а не при старте матча.</summary>
        public bool TryValidate(out string error)
        {
            try
            {
                ToMatchRules();
                error = null;
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                return false;
            }
        }

        private void OnValidate()
        {
            if (Units.Count == 0 && AbilityPool == null) return; // только что созданный ассет
            if (!TryValidate(out var error)) Debug.LogWarning($"MatchConfig '{name}': {error}", this);
        }
    }
}
