using System;
using System.Collections.Generic;
using Fortuna.Core.Cards;
using Fortuna.Core.Match;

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

        // Мана: первый игрок боя (см. BattleSetup.FirstPlayer) начинает с FirstPlayerStartingMana, второй — с SecondPlayerStartingMana.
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

        // Рука в бою (итерация 2, баг 1.1): столько карт на руках; недостающие добираются случайно
        // из своей колоды в начале своего хода, сыгранная карта сразу возвращается в колоду.
        public int HandSize { get; set; } = 4;

        // Лимит ходов боя (общий счётчик обеих сторон). 0 — без лимита (по умолчанию).
        // По лимиту бой заканчивается после последнего хода: побеждает генерал с большим HP, поровну — ничья.
        public int TurnLimit { get; set; } = 0;

        // Перки раунда (FIXES_v2 §7.3), по сторонам [Left, Right]; задаёт матч на раунд, в Classic нули.
        public int[] BonusStartMana { get; set; } = new int[2];
        public int[] BonusGeneralHp { get; set; } = new int[2];
        public int[] AbilityDiscount { get; set; } = new int[2];

        /// <summary>Независимая копия (матч подправляет числа на раунд: рост по раундам, перки).</summary>
        public GameRules Clone()
        {
            var copy = (GameRules)MemberwiseClone();
            copy.BonusStartMana = (int[])BonusStartMana.Clone();
            copy.BonusGeneralHp = (int[])BonusGeneralHp.Clone();
            copy.AbilityDiscount = (int[])AbilityDiscount.Clone();
            copy.Experimental = Experimental?.Clone();
            return copy;
        }

        // Механики FIXES_v2 (Буря, сужение, маг, возврат карт). Всё выключено — игра как раньше.
        public ExperimentalRules Experimental { get; set; } = ExperimentalRules.Classic();

        // Карты, известные бою. Руки (по 7 карт из аукциона) приходят в BattleSetup; колоды и добора в бою нет.
        public CardCatalog Cards { get; set; } = DefaultCards.CreateCatalog();

        public GridPos GetGeneralStart(PlayerId player) =>
            player == PlayerId.Left ? LeftGeneralStart : RightGeneralStart;

        public int GetStartingMana(PlayerId player, PlayerId firstPlayer) =>
            System.Math.Min((player == firstPlayer ? FirstPlayerStartingMana : SecondPlayerStartingMana) + BonusStartMana[(int)player], MaxMana);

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
            if (Cards == null) throw new InvalidOperationException("Card catalog is required.");
            if (ManaGrowthPerTurn < 0) throw new InvalidOperationException("ManaGrowthPerTurn must be >= 0.");
            if (HandSize < 1) throw new InvalidOperationException("HandSize must be >= 1.");
            if (Experimental == null) throw new InvalidOperationException("Experimental rules are required (use ExperimentalRules.Classic()).");
            Experimental.Validate();
            if (TurnLimit < 0) throw new InvalidOperationException("TurnLimit must be >= 0 (0 — no limit).");
        }
    }
}
