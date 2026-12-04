using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Match;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>FIXES_v2 этап 2: Буря, сужение поля, возврат карты юнита, маг (FIXES_v2 Решения §2–§4).</summary>
    public class StormShrinkTests
    {
        private static GameRules Rules(ExperimentalRules ex, int width = 9, int height = 5, GridPos? leftStart = null, GridPos? rightStart = null)
        {
            var rules = new GameRules { Experimental = ex, BoardWidth = width, BoardHeight = height };
            if (leftStart.HasValue) rules.LeftGeneralStart = leftStart.Value;
            if (rightStart.HasValue) rules.RightGeneralStart = rightStart.Value;
            return rules;
        }

        /// <summary>Сыграть n ходов подряд (пустые EndTurn) и собрать все события.</summary>
        private static List<IGameEvent> EndTurns(GameEngine engine, int turns)
        {
            var events = new List<IGameEvent>();
            for (int i = 0; i < turns && !engine.State.IsOver; i++)
            {
                var result = engine.EndTurn();
                result.AssertAccepted();
                events.AddRange(result.Events);
            }
            return events;
        }

        // ---------- Буря ----------

        [Test]
        public void Storm_Off_NeverHits()
        {
            var engine = StartLeftFirst(Rules(new ExperimentalRules { StormStartRound = 1 }));
            var events = EndTurns(engine, 60);
            Assert.IsFalse(events.Any(e => e is StormHit));
            Assert.AreEqual(25, engine.State.GetGeneral(PlayerId.Left).Hp);
        }

        [Test]
        public void Storm_HitsAtEndOfStartRound_ThenGrows()
        {
            var engine = StartLeftFirst(Rules(new ExperimentalRules { Storm = true, StormStartRound = 2, StormFirstDamage = 1, StormDamageStep = 1 }));

            EndTurns(engine, 2); // конец раунда 1 — Бури нет
            Assert.AreEqual(25, engine.State.GetGeneral(PlayerId.Left).Hp);

            var events = EndTurns(engine, 2); // конец раунда 2: урон 1
            Assert.AreEqual(24, engine.State.GetGeneral(PlayerId.Left).Hp);
            Assert.AreEqual(24, engine.State.GetGeneral(PlayerId.Right).Hp);
            Assert.AreEqual(1, events.OfType<StormHit>().Single().Damage);

            EndTurns(engine, 2); // раунд 3: урон 2
            Assert.AreEqual(22, engine.State.GetGeneral(PlayerId.Left).Hp);
        }

        [Test]
        public void Storm_BothGeneralsDie_MoreHpBeforeHitWins()
        {
            var engine = StartLeftFirst(Rules(new ExperimentalRules { Storm = true, StormStartRound = 1, StormFirstDamage = 10 }));
            engine.State.GetGeneral(PlayerId.Left).Hp = 3;
            engine.State.GetGeneral(PlayerId.Right).Hp = 7;

            EndTurns(engine, 2);

            Assert.IsTrue(engine.State.IsOver);
            Assert.AreEqual(PlayerId.Right, engine.State.Winner);
        }

        [Test]
        public void Storm_BothGeneralsDie_EqualHp_Draw()
        {
            var engine = StartLeftFirst(Rules(new ExperimentalRules { Storm = true, StormStartRound = 1, StormFirstDamage = 30 }));

            EndTurns(engine, 2);

            Assert.IsTrue(engine.State.IsOver);
            Assert.IsNull(engine.State.Winner);
            Assert.IsTrue(engine.State.IsDraw);
        }

        [Test]
        public void Storm_OneGeneralDies_OtherWins()
        {
            var engine = StartLeftFirst(Rules(new ExperimentalRules { Storm = true, StormStartRound = 1, StormFirstDamage = 5 }));
            engine.State.GetGeneral(PlayerId.Left).Hp = 4;

            EndTurns(engine, 2);

            Assert.AreEqual(PlayerId.Right, engine.State.Winner);
        }

        // ---------- Сужение: поле и предупреждение ----------

        [Test]
        public void Shrink_Off_BoardNeverChanges()
        {
            var engine = StartLeftFirst(Rules(new ExperimentalRules { ShrinkRound1 = 1, ShrinkRound2 = 2 }));
            var events = EndTurns(engine, 60);
            Assert.IsFalse(events.Any(e => e is BoardShrunk || e is ShrinkWarning));
            Assert.AreEqual(9, engine.State.Board.ColumnCount);
        }

        [Test]
        public void Shrink_TwoSteps_9To7To5_WarningRoundBefore()
        {
            var ex = new ExperimentalRules { Shrink = true, ShrinkRound1 = 3, ShrinkRound2 = 5 };
            var engine = StartLeftFirst(Rules(ex));

            var round1 = EndTurns(engine, 2);
            Assert.IsFalse(round1.Any(e => e is ShrinkWarning));

            var round2 = EndTurns(engine, 2); // конец раунда 2 — за раунд до сужения
            var warning = round2.OfType<ShrinkWarning>().Single();
            Assert.AreEqual(0, warning.LeftColumn);
            Assert.AreEqual(8, warning.RightColumn);
            Assert.AreEqual(9, engine.State.Board.ColumnCount);

            var round3 = EndTurns(engine, 2);
            Assert.AreEqual(7, engine.State.Board.ColumnCount);
            Assert.AreEqual(1, round3.OfType<BoardShrunk>().Single().MinCol);
            Assert.AreEqual(7, round3.OfType<BoardShrunk>().Single().MaxCol);
            Assert.IsFalse(engine.State.Board.IsInside(P(0, 2)));
            Assert.IsFalse(engine.State.Board.IsInside(P(8, 2)));

            var round4 = EndTurns(engine, 2);
            Assert.AreEqual(1, round4.OfType<ShrinkWarning>().Count());
            EndTurns(engine, 2);
            Assert.AreEqual(5, engine.State.Board.ColumnCount);
            EndTurns(engine, 40);
            Assert.AreEqual(5, engine.State.Board.ColumnCount, "Больше двух сужений не бывает.");
        }

        [Test]
        public void Shrink_Count1_OnlyOnce()
        {
            var engine = StartLeftFirst(Rules(new ExperimentalRules { Shrink = true, ShrinkCount = 1, ShrinkRound1 = 1 }));
            EndTurns(engine, 40);
            Assert.AreEqual(7, engine.State.Board.ColumnCount);
        }

        [Test]
        public void Shrink_Row_Shape_FollowsNewBounds()
        {
            var engine = StartLeftFirst(Rules(new ExperimentalRules { Shrink = true, ShrinkRound1 = 1 }));
            EndTurns(engine, 2);
            var cells = new Core.Shapes.RowShape().GetCells(engine.State.Board, P(4, 2), 0);
            Assert.AreEqual(7, cells.Count);
            Assert.IsTrue(cells.All(c => c.Col >= 1 && c.Col <= 7));
        }

        [Test]
        public void Shrink_Clone_KeepsBounds()
        {
            var engine = StartLeftFirst(Rules(new ExperimentalRules { Shrink = true, ShrinkRound1 = 1 }));
            EndTurns(engine, 2);
            var copy = engine.CloneForSimulation();
            Assert.AreEqual(7, copy.State.Board.ColumnCount);
            Assert.IsFalse(copy.State.Board.IsInside(P(0, 0)));
        }

        // ---------- Сужение: юнит на исчезающей клетке ----------

        private static GameEngine Shrinking(ShrinkMode mode, int damage = 2) =>
            StartLeftFirst(Rules(new ExperimentalRules { Shrink = true, ShrinkRound1 = 1, ShrinkMode = mode, ShrinkDamage = damage }));

        [Test]
        public void Shift_UnitOnEdge_MovesToNearestFreeCell()
        {
            var engine = Shrinking(ShrinkMode.Shift);
            var unit = engine.Spawn(PlayerId.Left, 0, 4);

            var events = EndTurns(engine, 2);

            Assert.IsTrue(engine.State.TryGetUnit(unit.Id, out var moved));
            Assert.AreEqual(P(1, 3), moved.Position, "Ближайшие (1,3) и (1,4): (1,3) ближе к центру.");
            Assert.AreEqual(3, moved.Hp, "Сдвиг не наносит урона.");
            Assert.IsTrue(events.OfType<UnitRelocated>().Any(e => e.UnitId == unit.Id));
        }

        [Test]
        public void Shift_General_MovesToo()
        {
            var engine = Shrinking(ShrinkMode.Shift);
            var general = engine.State.GetGeneral(PlayerId.Left);

            EndTurns(engine, 2);

            Assert.AreEqual(P(1, 2), general.Position);
            Assert.AreEqual(25, general.Hp);
        }

        [Test]
        public void Shift_Tie_PrefersCellCloserToCenter()
        {
            var engine = Shrinking(ShrinkMode.Shift);
            engine.State.GetGeneral(PlayerId.Left); // генерал сам займёт (1,2)
            var unit = engine.Spawn(PlayerId.Left, 0, 3); // соседи справа: (1,2) занят генералом, (1,3), (1,4)

            EndTurns(engine, 2);

            Assert.AreEqual(P(1, 3), engine.State.GetUnit(unit.Id).Position);
        }

        [Test]
        public void Shift_NoFreeCells_RegularUnitDies()
        {
            // Поле 5×1: генералы в колонках 1 и 3, юниты на краях — свободных клеток нет.
            var engine = StartLeftFirst(Rules(new ExperimentalRules { Shrink = true, ShrinkRound1 = 1, ShrinkMode = ShrinkMode.Shift },
                width: 5, height: 1, leftStart: P(1, 0), rightStart: P(3, 0)));
            var a = engine.Spawn(PlayerId.Left, 0, 0);
            var b = engine.Spawn(PlayerId.Left, 2, 0);
            var c = engine.Spawn(PlayerId.Right, 4, 0);

            var events = EndTurns(engine, 2);

            Assert.IsFalse(engine.State.TryGetUnit(a.Id, out _));
            Assert.IsFalse(engine.State.TryGetUnit(c.Id, out _));
            Assert.IsTrue(engine.State.TryGetUnit(b.Id, out _));
            Assert.AreEqual(2, events.OfType<UnitDied>().Count());
            Assert.AreEqual(3, engine.State.Board.ColumnCount);
        }

        [Test]
        public void Shift_NoFreeCells_GeneralTakesNearestUnitCell_ThatUnitDies()
        {
            // Поле 5×1: генералы на краях, колонки 1–3 заняты юнитами.
            var engine = StartLeftFirst(Rules(new ExperimentalRules { Shrink = true, ShrinkRound1 = 1, ShrinkMode = ShrinkMode.Shift },
                width: 5, height: 1, leftStart: P(0, 0), rightStart: P(4, 0)));
            var a = engine.Spawn(PlayerId.Left, 1, 0);
            var b = engine.Spawn(PlayerId.Left, 2, 0);
            var c = engine.Spawn(PlayerId.Right, 3, 0);

            EndTurns(engine, 2);

            Assert.IsFalse(engine.State.IsOver);
            Assert.IsFalse(engine.State.TryGetUnit(a.Id, out _), "Ближайший юнит у левого генерала погиб (даже свой).");
            Assert.IsFalse(engine.State.TryGetUnit(c.Id, out _), "И у правого.");
            Assert.IsTrue(engine.State.TryGetUnit(b.Id, out _));
            Assert.AreEqual(P(1, 0), engine.State.GetGeneral(PlayerId.Left).Position);
            Assert.AreEqual(P(3, 0), engine.State.GetGeneral(PlayerId.Right).Position);
        }

        [Test]
        public void Damage_Survivor_MovesWithDamage_WeakDies()
        {
            var engine = Shrinking(ShrinkMode.Damage, damage: 2);
            var tough = engine.Spawn(PlayerId.Left, 0, 4, new UnitStats("tough", 5, 1, 2));
            var weak = engine.Spawn(PlayerId.Right, 8, 0, new UnitStats("weak", 2, 1, 2));
            var general = engine.State.GetGeneral(PlayerId.Left);

            EndTurns(engine, 2);

            Assert.AreEqual(3, engine.State.GetUnit(tough.Id).Hp);
            Assert.AreEqual(P(1, 3), engine.State.GetUnit(tough.Id).Position);
            Assert.IsFalse(engine.State.TryGetUnit(weak.Id, out _), "Урон 2 убил юнита с 2 HP.");
            Assert.AreEqual(23, general.Hp);
            Assert.AreEqual(P(1, 2), general.Position);
        }

        [Test]
        public void Damage_BothGeneralsDie_MoreHpBeforeWins()
        {
            var engine = Shrinking(ShrinkMode.Damage, damage: 50);
            engine.State.GetGeneral(PlayerId.Left).Hp = 9;
            engine.State.GetGeneral(PlayerId.Right).Hp = 4;

            EndTurns(engine, 2);

            Assert.IsTrue(engine.State.IsOver);
            Assert.AreEqual(PlayerId.Left, engine.State.Winner);
        }

        [Test]
        public void Damage_BothGeneralsDie_EqualHp_Draw()
        {
            var engine = Shrinking(ShrinkMode.Damage, damage: 50);
            EndTurns(engine, 2);
            Assert.IsTrue(engine.State.IsDraw);
        }

        [Test]
        public void Death_RegularUnitDies_GeneralSurvivesAndMoves()
        {
            var engine = Shrinking(ShrinkMode.Death);
            var unit = engine.Spawn(PlayerId.Left, 0, 4);
            var general = engine.State.GetGeneral(PlayerId.Left);

            EndTurns(engine, 2);

            Assert.IsFalse(engine.State.TryGetUnit(unit.Id, out _));
            Assert.IsFalse(engine.State.IsOver);
            Assert.AreEqual(25, general.Hp);
            Assert.AreEqual(P(1, 2), general.Position);
        }

        [Test]
        public void Shrink_ThenStorm_InSameRound_ShrinkFirst()
        {
            var ex = new ExperimentalRules { Shrink = true, ShrinkRound1 = 1, Storm = true, StormStartRound = 1 };
            var engine = StartLeftFirst(Rules(ex));

            var events = EndTurns(engine, 2);

            int shrunk = events.FindIndex(e => e is BoardShrunk);
            int storm = events.FindIndex(e => e is StormHit);
            Assert.GreaterOrEqual(shrunk, 0);
            Assert.Greater(storm, shrunk);
        }

        [Test]
        public void Shrink_SameSeed_SameResult()
        {
            string Run()
            {
                var engine = Shrinking(ShrinkMode.Shift);
                foreach (int r in new[] { 0, 1, 3, 4 }) engine.Spawn(PlayerId.Left, 0, r);
                var events = EndTurns(engine, 2);
                return string.Join("|", events.Select(BotMatch.Dump));
            }
            Assert.AreEqual(Run(), Run());
        }

        // ---------- Возврат карты юнита ----------

        private static GameEngine ReturnOnDeath() =>
            StartLeftFirst(Rules(new ExperimentalRules { ReturnUnitCardOnDeath = true }));

        [Test]
        public void ReturnOnDeath_Off_UnitCardReturnsAtOnce()
        {
            var engine = StartLeftFirst();
            engine.SetMana(PlayerId.Left, 6);
            var deck = engine.State.GetPlayer(PlayerId.Left).Deck.Count;
            var card = engine.GiveCard(PlayerId.Left, CardIds.Minion);

            engine.Summon(PlayerId.Left, card, 1, 2).AssertAccepted();

            Assert.AreEqual(deck + 1, engine.State.GetPlayer(PlayerId.Left).Deck.Count);
        }

        [Test]
        public void ReturnOnDeath_UnitCardStaysOut_UntilUnitDies()
        {
            var engine = ReturnOnDeath();
            engine.SetMana(PlayerId.Left, 6);
            var player = engine.State.GetPlayer(PlayerId.Left);
            int deck = player.Deck.Count;
            var card = engine.GiveCard(PlayerId.Left, CardIds.Minion);

            engine.Summon(PlayerId.Left, card, 1, 2).AssertAccepted();
            Assert.AreEqual(deck, player.Deck.Count, "Юнит жив — карта не вернулась.");
            Assert.IsFalse(player.Deck.Contains(card));

            var unit = engine.State.GetUnitAt(P(1, 2));
            unit.Hp = 0;
            engine.Execute(new Fortuna.Core.Commands.EndTurnCommand(PlayerId.Left)).AssertAccepted();
            Assert.IsTrue(player.Deck.Contains(card), "Юнит погиб — карта вернулась в колоду.");
        }

        [Test]
        public void ReturnOnDeath_AbilityCardStillReturnsAtOnce()
        {
            var engine = ReturnOnDeath();
            engine.SetMana(PlayerId.Left, 6);
            int deck = engine.State.GetPlayer(PlayerId.Left).Deck.Count;
            engine.CastNew(PlayerId.Left, CardIds.FireballPoint, 6, 2).AssertAccepted();
            Assert.AreEqual(deck + 1, engine.State.GetPlayer(PlayerId.Left).Deck.Count);
        }

        [Test]
        public void ReturnOnDeath_AllUnitsAlive_HandSmallerOrEmpty_TurnStillEndable()
        {
            var engine = ReturnOnDeath();
            var left = engine.State.GetPlayer(PlayerId.Left);
            left.HandCards.Clear();
            left.DeckCards.Clear(); // все карты «на поле»: ни в руке, ни в колоде

            engine.EndTurn().AssertAccepted();       // ход Left завершается с пустой рукой
            engine.EndTurn().AssertAccepted();       // Right
            Assert.AreEqual(PlayerId.Left, engine.State.CurrentPlayer);
            Assert.AreEqual(0, left.Hand.Count, "Добирать нечего — рука пуста, ход идёт.");
            engine.EndTurn().AssertAccepted();
        }

        [Test]
        public void ReturnOnDeath_Clone_KeepsBinding()
        {
            var engine = ReturnOnDeath();
            engine.SetMana(PlayerId.Left, 6);
            var card = engine.GiveCard(PlayerId.Left, CardIds.Minion);
            engine.Summon(PlayerId.Left, card, 1, 2).AssertAccepted();

            var copy = engine.CloneForSimulation();
            copy.State.GetUnitAt(P(1, 2)).Hp = 0;
            copy.EndTurn().AssertAccepted();

            Assert.IsTrue(copy.State.GetPlayer(PlayerId.Left).Deck.Any(c => c.Id == card.Id));
            Assert.IsFalse(engine.State.GetPlayer(PlayerId.Left).Deck.Any(c => c.Id == card.Id), "Оригинал не затронут.");
        }

        // ---------- Маг ----------

        private static List<GridPos> MinionCells(GameEngine engine) =>
            engine.State.Units.Where(u => u.DefinitionId == CardIds.MageMinion).Select(u => u.Position).ToList();

        private static GameEngine Mage(ExperimentalRules ex)
        {
            var engine = StartLeftFirst(Rules(ex));
            engine.SetMana(PlayerId.Left, 6);
            engine.Spawn(PlayerId.Left, 2, 1);
            engine.Summon(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Mage), 3, 2).AssertAccepted();
            return engine;
        }

        [Test]
        public void Mage_FewerMinions_TwoOnFreeCross()
        {
            var engine = Mage(new ExperimentalRules { MageFewerMinions = true, MageMinionCount = 2 });
            var cells = MinionCells(engine);
            Assert.AreEqual(2, cells.Count);
            CollectionAssert.IsSubsetOf(cells, new[] { P(3, 3), P(3, 1), P(2, 2), P(4, 2) });
        }

        [Test]
        public void Mage_CrossOnly_AllFourOnCross()
        {
            var engine = Mage(new ExperimentalRules { MageCrossOnly = true });
            CollectionAssert.AreEquivalent(new[] { P(3, 3), P(3, 1), P(2, 2), P(4, 2) }, MinionCells(engine));
        }

        [Test]
        public void Mage_CrossOnly_OccupiedCrossCell_NotReplaced()
        {
            var engine = StartLeftFirst(Rules(new ExperimentalRules { MageCrossOnly = true }));
            engine.SetMana(PlayerId.Left, 6);
            engine.Spawn(PlayerId.Left, 2, 1);
            engine.Spawn(PlayerId.Right, 4, 2); // правая клетка креста занята врагом

            engine.Summon(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Mage), 3, 2).AssertAccepted();

            CollectionAssert.AreEquivalent(new[] { P(3, 3), P(3, 1), P(2, 2) }, MinionCells(engine), "Три миньона; диагонали не используются.");
        }

        [Test]
        public void Mage_CrossOnlyAndTwoMinions_AtMostTwo_OnlyFreeCross()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                var engine = StartLeftFirst(Rules(new ExperimentalRules { MageCrossOnly = true, MageFewerMinions = true, MageMinionCount = 2 }));
                engine.SetMana(PlayerId.Left, 6);
                engine.Spawn(PlayerId.Left, 2, 1);
                engine.Spawn(PlayerId.Right, 4, 2);
                engine.Summon(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Mage), 3, 2).AssertAccepted();

                var cells = MinionCells(engine);
                Assert.AreEqual(2, cells.Count);
                CollectionAssert.IsSubsetOf(cells, new[] { P(3, 3), P(3, 1), P(2, 2) });
            }
        }

        [Test]
        public void Mage_CrossOnly_OneFreeCrossCell_OneMinion()
        {
            var engine = StartLeftFirst(Rules(new ExperimentalRules { MageCrossOnly = true, MageFewerMinions = true, MageMinionCount = 2 }));
            engine.SetMana(PlayerId.Left, 6);
            engine.Spawn(PlayerId.Left, 2, 1);
            engine.Spawn(PlayerId.Right, 4, 2);
            engine.Spawn(PlayerId.Right, 3, 3);
            engine.Spawn(PlayerId.Right, 3, 1);

            engine.Summon(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Mage), 3, 2).AssertAccepted();

            CollectionAssert.AreEquivalent(new[] { P(2, 2) }, MinionCells(engine));
        }

        [Test]
        public void Mage_FewerMinionsWithoutCrossOnly_TopsUpFromNeighbours()
        {
            var engine = StartLeftFirst(Rules(new ExperimentalRules { MageFewerMinions = true, MageMinionCount = 2 }));
            engine.SetMana(PlayerId.Left, 6);
            engine.Spawn(PlayerId.Left, 2, 1);
            engine.Spawn(PlayerId.Right, 4, 2);
            engine.Spawn(PlayerId.Right, 3, 3);
            engine.Spawn(PlayerId.Right, 3, 1);
            engine.Spawn(PlayerId.Right, 2, 2); // весь крест занят

            engine.Summon(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Mage), 3, 2).AssertAccepted();

            Assert.AreEqual(2, MinionCells(engine).Count, "Крест занят — добор до 2 из соседних клеток.");
        }

        [Test]
        public void Mage_MinionsWait_CannotMoveOnSummonTurn_ActNextTurn()
        {
            var engine = Mage(new ExperimentalRules { MinionsWait = true });
            var minion = engine.State.Units.First(u => u.DefinitionId == CardIds.MageMinion);
            Assert.IsFalse(minion.CanMove);
            Assert.IsFalse(minion.CanAttack);

            EndTurns(engine, 2);
            Assert.IsTrue(engine.State.GetUnit(minion.Id).CanMove);
        }

        [Test]
        public void Mage_Classic_MinionsActAtOnce()
        {
            var engine = Mage(ExperimentalRules.Classic());
            var minion = engine.State.Units.First(u => u.DefinitionId == CardIds.MageMinion);
            Assert.IsTrue(minion.CanMove);
        }

        // ---------- Бот против бота ----------

        private static IEnumerable<TestCaseData> BotCases()
        {
            yield return new TestCaseData(new ExperimentalRules { Storm = true, StormStartRound = 3 }).SetName("Storm");
            foreach (ShrinkMode mode in System.Enum.GetValues(typeof(ShrinkMode)))
                yield return new TestCaseData(new ExperimentalRules { Shrink = true, ShrinkRound1 = 3, ShrinkRound2 = 5, ShrinkMode = mode, Storm = true, StormStartRound = 6 })
                    .SetName("ShrinkAndStorm_" + mode);
            yield return new TestCaseData(new ExperimentalRules { ReturnUnitCardOnDeath = true }).SetName("ReturnOnDeath");
            yield return new TestCaseData(new ExperimentalRules { MageFewerMinions = true, MinionsWait = true, MageCrossOnly = true }).SetName("MageSwitches");
            yield return new TestCaseData(ExperimentalRules.Classic().WithAllOn()).SetName("AllOn");
        }

        [TestCaseSource(nameof(BotCases))]
        public void BotVsBot_Finishes_NoExceptions(ExperimentalRules ex)
        {
            // Классический бой без Бури может длиться долго — для проверки правил хватает нескольких зёрен.
            foreach (int seed in new[] { 11, 22, 33 })
            {
                var result = BotMatch.Play(BotMatch.Rules(ex), seed, maxSteps: 40000);
                Assert.IsTrue(result.Finished, $"Матч не закончился (seed {seed}, шагов {result.Steps}).");
            }
        }
    }
}
