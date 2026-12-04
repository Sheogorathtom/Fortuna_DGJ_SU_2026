using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using NUnit.Framework;

namespace Fortuna.Core.Tests
{
    /// <summary>Короткие хелперы для сценариев: старт матча, спавн юнитов, выполнение команд.</summary>
    internal static class TestGame
    {
        public static readonly UnitStats Minion = new UnitStats("minion", maxHp: 3, attack: 4, moveRange: 2);
        public static readonly UnitStats Healer = new UnitStats("healer", maxHp: 3, attack: 2, moveRange: 2);

        public const int Seed = 12345;

        /// <summary>Бой с примерными руками по 7 карт. По умолчанию первым ходит Right (как раунд 2 матча).</summary>
        public static GameEngine Start(GameRules rules = null, int seed = Seed, PlayerId first = PlayerId.Right)
        {
            var engine = GameEngine.CreateNew(rules ?? new GameRules(), seed);
            engine.StartBattle(Setup(first));
            return engine;
        }

        public static BattleSetup Setup(PlayerId first) =>
            new BattleSetup(first, DefaultCards.CreateSampleHand(), DefaultCards.CreateSampleHand());

        /// <summary>Бой, в котором первым ходит Left (тестам движения так проще).</summary>
        public static GameEngine StartLeftFirst(GameRules rules = null) => Start(rules, first: PlayerId.Left);

        public static Unit Spawn(this GameEngine engine, PlayerId owner, int col, int row, UnitStats stats = null, bool summoningSick = false) =>
            engine.State.SpawnUnit(owner, stats ?? Minion, new GridPos(col, row), summoningSick);

        public static CommandResult Move(this GameEngine engine, Unit unit, int col, int row) =>
            engine.Execute(new MoveCommand(unit.Owner, unit.Id, new GridPos(col, row)));

        public static CommandResult Attack(this GameEngine engine, Unit attacker, Unit target) =>
            engine.Execute(new AttackCommand(attacker.Owner, attacker.Id, target.Id));

        /// <summary>Положить в руку конкретную карту (колода случайна — тестам нужна определённость).</summary>
        public static CardInstance GiveCard(this GameEngine engine, PlayerId player, string cardId)
        {
            var card = engine.State.CreateCard(engine.Rules.Cards.Get(cardId));
            engine.State.GetPlayer(player).HandCards.Add(card);
            return card;
        }

        public static void SetMana(this GameEngine engine, PlayerId player, int mana) =>
            engine.State.GetPlayer(player).RefillMana(mana);

        public static CommandResult Summon(this GameEngine engine, PlayerId player, CardInstance card, int col, int row, Unit target = null) =>
            engine.Execute(PlayCardCommand.Summon(player, card.Id, P(col, row), target?.Position));

        /// <summary>Способность без цели (Хил: всё поле).</summary>
        public static CommandResult Cast(this GameEngine engine, PlayerId player, CardInstance card) =>
            engine.Execute(PlayCardCommand.Cast(player, card.Id));

        /// <summary>Способность по клетке (col,row) с вариантом формы.</summary>
        public static CommandResult Cast(this GameEngine engine, PlayerId player, CardInstance card, int col, int row, int variant = 0) =>
            engine.Execute(PlayCardCommand.Cast(player, card.Id, P(col, row), variant));

        /// <summary>Выдать карту и сразу сыграть её по клетке — для коротких сценариев способностей.</summary>
        public static CommandResult CastNew(this GameEngine engine, PlayerId player, string cardId, int col, int row, int variant = 0) =>
            engine.Cast(player, engine.GiveCard(player, cardId), col, row, variant);

        public static CommandResult EndTurn(this GameEngine engine) =>
            engine.Execute(new EndTurnCommand(engine.State.CurrentPlayer));

        public static void AssertAccepted(this CommandResult result) =>
            Assert.IsTrue(result.IsAccepted, result.ToString());

        public static void AssertRejected(this CommandResult result, RuleViolation expected)
        {
            Assert.IsFalse(result.IsAccepted, "Command was expected to be rejected.");
            Assert.AreEqual(expected, result.Validation.Violation, result.ToString());
            Assert.IsEmpty(result.Events, "Rejected commands must not emit events.");
        }

        public static GridPos[] ReachableCells(this GameEngine engine, Unit unit) =>
            Rules.MovementRules.GetReachableCells(engine.State, engine.Rules, unit).Keys.ToArray();

        public static GridPos P(int col, int row) => new GridPos(col, row);
    }
}
