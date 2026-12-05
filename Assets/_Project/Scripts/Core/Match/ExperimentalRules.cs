using System;

namespace Fortuna.Core.Match
{
    /// <summary>Юнит на исчезающей клетке при сужении поля (FIXES_v2 Решения §2).</summary>
    public enum ShrinkMode
    {
        /// <summary>Переходит на ближайшую свободную клетку.</summary>
        Shift,
        /// <summary>Получает урон; выжил — переходит.</summary>
        Damage,
        /// <summary>Обычный юнит погибает; генерал переходит.</summary>
        Death,
    }

    /// <summary>С какой суммы начинается набор ставки на аукционе (FIXES_v2 Решения §5).</summary>
    public enum BidMode
    {
        /// <summary>Каждый свой ход торгов — с нуля (итерация 2, 1.3).</summary>
        FromZero,
        /// <summary>В пределах одного лота — с моей прошлой ставки; на новом лоте с нуля.</summary>
        KeepMyLast,
    }

    /// <summary>
    /// Экспериментальные механики FIXES_v2. Каждая — отдельный переключатель; всё выключено = игра как раньше.
    /// Чистые данные: заполняются из MatchConfig (с учётом профиля) при старте матча и дальше не меняются.
    /// </summary>
    public sealed class ExperimentalRules
    {
        // ---------- Конец боя ----------
        /// <summary>Буря: с раунда боя StormStartRound в конце раунда оба генерала получают урон, растущий на шаг.</summary>
        public bool Storm;
        public int StormStartRound = 12;
        public int StormFirstDamage = 1;
        public int StormDamageStep = 1;

        /// <summary>Сужение поля: убираются обе крайние колонки, не больше 2 раз.</summary>
        public bool Shrink;
        public int ShrinkCount = 2;
        public int ShrinkRound1 = 12;
        public int ShrinkRound2 = 14;
        public ShrinkMode ShrinkMode = ShrinkMode.Shift;
        public int ShrinkDamage = 2;

        // ---------- Маг и возврат карт ----------
        /// <summary>Карта юнита возвращается в колоду, только когда её юнит погиб.</summary>
        public bool ReturnUnitCardOnDeath;
        /// <summary>Маг призывает MageMinionCount вместо числа из карты.</summary>
        public bool MageFewerMinions;
        public int MageMinionCount = 2;
        /// <summary>Миньоны мага действуют со следующего своего хода.</summary>
        public bool MinionsWait;
        /// <summary>Миньоны только на свободных клетках креста, занятые не заменяются.</summary>
        public bool MageCrossOnly;

        // ---------- Бой ----------
        /// <summary>Лечение поднимает HP выше максимума на OverhealCap (кроме генералов).</summary>
        public bool Overheal;
        public int OverhealCap = 3;
        /// <summary>Убил атакой и выжил — занимает клетку убитого.</summary>
        public bool OccupyKilledCell;
        /// <summary>Стан не действует на генералов (в том числе в области).</summary>
        public bool StunSparesGenerals;
        /// <summary>Сумма бафов атаки юнита не больше BuffAttackCap (как потолок лечения).</summary>
        public bool BuffAttackLimit;
        public int BuffAttackCap = 3;

        // ---------- Аукцион ----------
        public BidMode BidMode = BidMode.FromZero;
        /// <summary>Тайные лоты: карта рубашкой вверх, виден только тип; открывается после продажи.</summary>
        public bool SecretLots;
        public int SecretLotCount = 1;

        // ---------- Рост по раундам ----------
        public bool RoundGrowth;
        public int CoinsPerRound = 4;
        public int StartManaPerRound = 1;
        public int MaxManaPerRound = 1;
        /// <summary>Проигравшему прошлый раунд ещё столько монет (0 — выключено).</summary>
        public int LoserBonusCoins = 3;

        // ---------- Перки ----------
        public bool Perks;
        public int PerkChoices = 3;
        public int TreasuryCoins = 4;
        public int RushMana = 1;
        public int FortressHp = 5;
        public int KnackDiscount = 1;

        // ---------- Интерфейс (правил не меняет) ----------
        public bool DamagePreview;
        public bool OneClickAttack;
        public bool CardZoom;
        public bool OpponentDeckButton;
        public bool GameFeel;

        /// <summary>Всё выключено — правила как до FIXES_v2.</summary>
        public static ExperimentalRules Classic() => new ExperimentalRules();

        /// <summary>Включить все механики (числа и режимы остаются как заданы).</summary>
        public ExperimentalRules WithAllOn()
        {
            var copy = Clone();
            copy.Storm = copy.Shrink = true;
            copy.ReturnUnitCardOnDeath = copy.MageFewerMinions = copy.MinionsWait = copy.MageCrossOnly = true;
            copy.Overheal = copy.OccupyKilledCell = copy.StunSparesGenerals = copy.BuffAttackLimit = true;
            copy.BidMode = BidMode.KeepMyLast;
            copy.SecretLots = true;
            copy.RoundGrowth = copy.Perks = true;
            copy.DamagePreview = copy.OneClickAttack = copy.CardZoom = copy.OpponentDeckButton = copy.GameFeel = true;
            return copy;
        }

        /// <summary>
        /// Профиль Classic2 (основной): Classic + выбранные механики. Числа остаются как заданы.
        /// Буря, сужение и MageCrossOnly выключены; возврат карты — только у Мага.
        /// </summary>
        public ExperimentalRules WithClassic2()
        {
            var copy = Clone();
            copy.Storm = copy.Shrink = false;
            copy.ReturnUnitCardOnDeath = copy.MageFewerMinions = copy.MinionsWait = true;
            copy.MageCrossOnly = false;
            copy.Overheal = copy.OccupyKilledCell = copy.StunSparesGenerals = copy.BuffAttackLimit = true;
            copy.BidMode = BidMode.KeepMyLast;
            copy.SecretLots = true;
            copy.RoundGrowth = false;
            copy.Perks = true;
            copy.DamagePreview = copy.OneClickAttack = copy.CardZoom = copy.OpponentDeckButton = copy.GameFeel = true;
            return copy;
        }

        /// <summary>Выключить все механики (числа и режимы остаются как заданы).</summary>
        public ExperimentalRules WithAllOff()
        {
            var copy = Clone();
            copy.Storm = copy.Shrink = false;
            copy.ReturnUnitCardOnDeath = copy.MageFewerMinions = copy.MinionsWait = copy.MageCrossOnly = false;
            copy.Overheal = copy.OccupyKilledCell = copy.StunSparesGenerals = copy.BuffAttackLimit = false;
            copy.BidMode = BidMode.FromZero;
            copy.SecretLots = false;
            copy.RoundGrowth = copy.Perks = false;
            copy.DamagePreview = copy.OneClickAttack = copy.CardZoom = copy.OpponentDeckButton = copy.GameFeel = false;
            return copy;
        }

        /// <summary>Включена хотя бы одна механика, меняющая правила.</summary>
        public bool AnyRuleChange =>
            Storm || Shrink || ReturnUnitCardOnDeath || MageFewerMinions || MinionsWait || MageCrossOnly
            || Overheal || OccupyKilledCell || StunSparesGenerals || BuffAttackLimit || BidMode != BidMode.FromZero || SecretLots || RoundGrowth || Perks;

        public ExperimentalRules Clone() => (ExperimentalRules)MemberwiseClone();

        public void Validate()
        {
            Require(StormStartRound >= 1, "Буря: раунд старта ≥ 1.");
            Require(StormFirstDamage >= 0 && StormDamageStep >= 0, "Буря: урон и шаг ≥ 0.");
            Require(ShrinkCount >= 0 && ShrinkCount <= 2, "Сужение: число сужений 0, 1 или 2.");
            Require(ShrinkRound1 >= 1, "Сужение: раунд первого сужения ≥ 1.");
            Require(ShrinkCount < 2 || ShrinkRound2 > ShrinkRound1, "Сужение: второе сужение позже первого.");
            Require(ShrinkDamage >= 0, "Сужение: урон ≥ 0.");
            Require(MageMinionCount >= 0, "Маг: число миньонов ≥ 0.");
            Require(OverhealCap >= 0, "Оверхил: потолок ≥ 0.");
            Require(SecretLotCount >= 0, "Тайные лоты: число ≥ 0.");
            Require(CoinsPerRound >= 0 && StartManaPerRound >= 0 && MaxManaPerRound >= 0 && LoserBonusCoins >= 0, "Рост по раундам: числа ≥ 0.");
            Require(PerkChoices >= 1, "Перки: выбор хотя бы из одного.");
            Require(TreasuryCoins >= 0 && RushMana >= 0 && FortressHp >= 0 && KnackDiscount >= 0, "Перки: числа ≥ 0.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
