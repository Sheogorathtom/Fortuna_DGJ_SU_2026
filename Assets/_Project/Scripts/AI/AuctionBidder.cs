using System;
using System.Collections.Generic;
using System.Linq;
using Fortuna.Core;
using Fortuna.Core.Auction;
using Fortuna.Core.Cards;

namespace Fortuna.AI
{
    /// <summary>Решение бота на аукционе. Ходит теми же командами, что и игрок.</summary>
    public interface IAuctionBidder
    {
        IAuctionCommand ChooseAction(AuctionEngine engine, PlayerId side);
    }

    /// <summary>Веса оценки ставок. Данные, а не код: баланс меняется здесь (или из инспектора через Game).</summary>
    [Serializable]
    public sealed class AuctionBidderWeights
    {
        /// <summary>Ценность карты за единицу её маны (дорогая карта сильнее).</summary>
        public double ValuePerMana = 1.0;

        /// <summary>Добавка юнитам: они остаются на доске и бьют каждый ход.</summary>
        public double UnitBonus = 0.5;

        /// <summary>
        /// Множитель «справедливой цены»: 1 — бот готов платить за карту средней ценности свою долю монет
        /// (монеты / сколько карт ещё нужно); больше — агрессивнее.
        /// </summary>
        public double Aggression = 1.2;

        /// <summary>Брать бесплатно (соперник без монет), если карта не хуже средней, умноженной на это.</summary>
        public double FreeTakeThreshold = 1.0;
    }

    /// <summary>
    /// Бот аукциона по ценности карты. Предел ставки = доля монет на одну недостающую карту × (ценность карты / средняя ценность)
    /// × агрессия. Повышает минимально, пока ставка в пределе, иначе пас. Колоду не подглядывает:
    /// средняя ценность считается по составу аукциона из правил (все типы юнитов и весь пул способностей).
    /// </summary>
    public sealed class ValueAuctionBidder : IAuctionBidder
    {
        private readonly AuctionBidderWeights _w;
        private readonly CardCatalog _catalog;

        public ValueAuctionBidder(CardCatalog catalog, AuctionBidderWeights weights = null)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _w = weights ?? new AuctionBidderWeights();
        }

        public IAuctionCommand ChooseAction(AuctionEngine engine, PlayerId side)
        {
            var state = engine.State;
            var pass = new PassCommand(side);
            if (!state.IsWaitingFor(side)) return pass;

            // Тайный лот: бот видит только тип (юнит или способность), а не карту — оценка по среднему этого типа.
            var visible = state.VisibleLot(side);
            double value = visible != null ? Value(visible) : AverageValueOfType(engine.Rules, engine.Rules.IsUnit(state.CurrentLot));
            double relative = value / AverageValue(engine.Rules);

            if (state.LotMode == LotMode.FreeChoice)
                return relative >= _w.FreeTakeThreshold ? PlaceBidCommand.TakeFree(side) : (IAuctionCommand)pass;

            int limit = MaxBid(engine, side, relative);
            int next = Math.Max(state.CurrentBid + 1, engine.Rules.MinOpeningBid);
            int coins = state.Get(side).Coins;

            if (next <= coins && (next <= limit || !state.HighBidder.HasValue))
                return new PlaceBidCommand(side, next); // открывающий обязан поставить хотя бы минимум
            return pass;
        }

        /// <summary>Сколько бот готов заплатить за текущий лот.</summary>
        public int MaxBid(AuctionEngine engine, PlayerId side, double relativeValue)
        {
            var me = engine.State.Get(side);
            int needed = Math.Max(1, engine.Rules.CardsPerPlayer - me.Cards.Count);
            double fairShare = (double)me.Coins / needed;
            int limit = (int)Math.Floor(fairShare * relativeValue * _w.Aggression);
            return Math.Min(me.Coins, Math.Max(0, limit));
        }

        public double Value(string cardId)
        {
            if (!_catalog.TryGet(cardId, out var card)) return 0;
            return card.ManaCost * _w.ValuePerMana + (card.Kind == CardKind.Unit ? _w.UnitBonus : 0);
        }

        /// <summary>Средняя ценность карт типа (по составу аукциона из правил, без колоды).</summary>
        private double AverageValueOfType(AuctionRules rules, bool isUnit)
        {
            var values = isUnit ? rules.UnitTypes.Select(Value) : rules.AbilityPool.Select(Value);
            var list = values.ToList();
            return list.Count > 0 ? list.Average() : AverageValue(rules);
        }

        private double AverageValue(AuctionRules rules)
        {
            var cards = new List<double>();
            foreach (var unit in rules.UnitTypes)
                for (int i = 0; i < rules.CopiesPerUnit; i++) cards.Add(Value(unit));
            double abilityAverage = rules.AbilityPool.Count > 0 ? rules.AbilityPool.Average(Value) : 0;
            for (int i = 0; i < rules.AbilitiesPerAuction; i++) cards.Add(abilityAverage);
            double average = cards.Count > 0 ? cards.Average() : 1;
            return average > 0 ? average : 1;
        }
    }
}

namespace Fortuna.AI
{
    /// <summary>Выбор перка ботом (FIXES_v2 §7.3): по простому приоритету, без скрытой информации.</summary>
    public static class PerkChooser
    {
        private static readonly Fortuna.Core.Match.PerkId[] Priority =
        {
            Fortuna.Core.Match.PerkId.Treasury, Fortuna.Core.Match.PerkId.Fortress, Fortuna.Core.Match.PerkId.Rush,
            Fortuna.Core.Match.PerkId.Knack, Fortuna.Core.Match.PerkId.Initiative, Fortuna.Core.Match.PerkId.Scouting,
        };

        public static Fortuna.Core.Match.PerkId Choose(System.Collections.Generic.IReadOnlyList<Fortuna.Core.Match.PerkId> options)
        {
            foreach (var perk in Priority)
                if (System.Linq.Enumerable.Contains(options, perk)) return perk;
            return options[0];
        }

        /// <summary>Инициатива: бот берёт ход вторым — там больше стартовой маны (темп уступаем ради маны).</summary>
        public static Fortuna.Core.PlayerId FirstFor(Fortuna.Core.PlayerId botSide) => botSide.Opponent();
    }
}
