using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Game.Board;
using Fortuna.Game.Config;
using Fortuna.Game.UI;
using Fortuna.Game.Units;
using UnityEngine;

namespace Fortuna.Game.Presentation
{
    /// <summary>Общие объекты сцены для всех презентеров. Новый презентер получает всё отсюда.</summary>
    public sealed class PresentationContext
    {
        public VisualConfig Config { get; }
        public GameRules Rules { get; }
        public BoardView Board { get; }
        public BattleHud Hud { get; }
        public Transform UnitsRoot { get; }
        public Dictionary<UnitId, UnitView> Units { get; } = new Dictionary<UnitId, UnitView>();

        public PresentationContext(VisualConfig config, GameRules rules, BoardView board, BattleHud hud, Transform unitsRoot)
        {
            Config = config;
            Rules = rules;
            Board = board;
            Hud = hud;
            UnitsRoot = unitsRoot;
        }

        public UnitView FindUnit(UnitId id) => Units.TryGetValue(id, out var view) ? view : null;

        public string CardName(string definitionId) =>
            Rules.Cards.TryGet(definitionId, out var card) ? card.DisplayName : definitionId;
    }

    /// <summary>Набор обработчиков событий. Новая визуальная механика — новый модуль, EventPlayer не меняется.</summary>
    public interface IPresenterModule
    {
        void Install(EventPlayer player);
    }
}
