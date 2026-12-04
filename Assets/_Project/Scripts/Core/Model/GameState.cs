using System;
using System.Collections.Generic;
using Fortuna.Core.Events;

namespace Fortuna.Core
{
    /// <summary>
    /// Полное состояние матча. Без ссылок на Unity и без логики правил:
    /// только данные и безопасные низкоуровневые операции (internal).
    /// Clone() даёт полностью независимую копию — на ней бот симулирует ходы.
    /// </summary>
    public sealed class GameState
    {
        private readonly PlayerState[] _players;
        private readonly SortedDictionary<UnitId, Unit> _units; // отсортировано → детерминированный порядок обхода
        private readonly Dictionary<UnitId, Cards.CardInstance> _unitCards = new Dictionary<UnitId, Cards.CardInstance>();
        private int _lastUnitId;
        private int _lastCardId;

        public Board Board { get; }

        /// <summary>Единственный источник случайности боя.</summary>
        public GameRandom Random { get; private set; }
        public PlayerId CurrentPlayer { get; internal set; }

        /// <summary>Кто ходит первым в этом бою (задаёт раунд матча). От него зависит стартовая мана.</summary>
        public PlayerId FirstPlayer { get; internal set; }

        /// <summary>Общий счётчик ходов обеих сторон (1 — первый ход матча, 0 — матч ещё не начат).</summary>
        public int TurnNumber { get; internal set; }

        /// <summary>
        /// Только на время одновременного урона по генералам (Буря, сужение): HP генералов ДО удара.
        /// Если оба погибли, побеждает тот, у кого было больше HP; поровну — ничья.
        /// </summary>
        internal bool HasTieBreak;
        internal int TieBreakLeftHp;
        internal int TieBreakRightHp;

        public bool IsOver { get; internal set; }

        /// <summary>Победитель; null — матч идёт или ничья.</summary>
        public PlayerId? Winner { get; internal set; }

        /// <summary>Почему бой окончен (смысл есть только при IsOver).</summary>
        public BattleEndReason EndReason { get; internal set; }

        /// <summary>Матч окончен без победителя (оба генерала погибли одновременно).</summary>
        public bool IsDraw => IsOver && Winner == null;

        public GameState(int boardWidth, int boardHeight, int seed = 1)
        {
            Board = new Board(boardWidth, boardHeight);
            _players = new[] { new PlayerState(PlayerId.Left), new PlayerState(PlayerId.Right) };
            _units = new SortedDictionary<UnitId, Unit>();
            Random = new GameRandom(seed);
        }

        private GameState(Board board, PlayerState[] players, SortedDictionary<UnitId, Unit> units, GameRandom random)
        {
            Board = board;
            _players = players;
            _units = units;
            Random = random;
        }

        internal Cards.CardInstance CreateCard(Cards.CardData definition) =>
            new Cards.CardInstance(new Cards.CardInstanceId(++_lastCardId), definition);

        public PlayerState GetPlayer(PlayerId id) => _players[(int)id];
        public PlayerState CurrentPlayerState => GetPlayer(CurrentPlayer);

        public IEnumerable<Unit> Units => _units.Values;

        public bool TryGetUnit(UnitId id, out Unit unit) => _units.TryGetValue(id, out unit);

        public Unit GetUnit(UnitId id) =>
            _units.TryGetValue(id, out var unit) ? unit : throw new KeyNotFoundException($"{id} not found.");

        /// <summary>Юнит в клетке или null.</summary>
        public Unit GetUnitAt(GridPos pos)
        {
            var id = Board.GetUnitIdAt(pos);
            return id.IsNone ? null : _units[id];
        }

        public Unit GetGeneral(PlayerId player)
        {
            var id = GetPlayer(player).GeneralId;
            return !id.IsNone && _units.TryGetValue(id, out var general) ? general : null;
        }

        internal Unit SpawnUnit(PlayerId owner, UnitStats stats, GridPos pos, bool summoningSick)
        {
            if (stats == null) throw new ArgumentNullException(nameof(stats));
            var id = new UnitId(++_lastUnitId);
            Board.Place(id, pos); // бросит, если клетка занята или вне доски
            var unit = new Unit(id, owner, stats, pos, summoningSick);
            _units.Add(id, unit);
            if (stats.IsGeneral) GetPlayer(owner).GeneralId = id;
            return unit;
        }

        internal void MoveUnit(Unit unit, GridPos to)
        {
            Board.Move(unit.Position, to);
            unit.Position = to;
        }

        internal void RemoveUnit(Unit unit)
        {
            Board.Clear(unit.Position);
            _units.Remove(unit.Id);
            // Возврат карты после гибели юнита (ReturnUnitCardOnDeath): привязка есть, только если механика включена.
            if (_unitCards.TryGetValue(unit.Id, out var card))
            {
                _unitCards.Remove(unit.Id);
                GetPlayer(unit.Owner).DeckCards.Add(card);
            }
        }

        /// <summary>Карта юнита остаётся «на поле» и вернётся в колоду, когда юнит погибнет.</summary>
        internal void BindCard(UnitId unit, Cards.CardInstance card) => _unitCards[unit] = card;

        public GameState Clone()
        {
            var units = new SortedDictionary<UnitId, Unit>();
            foreach (var pair in _units) units.Add(pair.Key, pair.Value.Clone());

            var copy = new GameState(
                Board.Clone(),
                new[] { _players[0].Clone(), _players[1].Clone() },
                units,
                Random.Clone())
            {
                _lastUnitId = _lastUnitId,
                HasTieBreak = HasTieBreak,
                TieBreakLeftHp = TieBreakLeftHp,
                TieBreakRightHp = TieBreakRightHp,
                _lastCardId = _lastCardId,
                CurrentPlayer = CurrentPlayer,
                FirstPlayer = FirstPlayer,
                TurnNumber = TurnNumber,
                IsOver = IsOver,
                Winner = Winner,
                EndReason = EndReason,
            };
            foreach (var pair in _unitCards) copy._unitCards.Add(pair.Key, pair.Value);
            return copy;
        }
    }
}
