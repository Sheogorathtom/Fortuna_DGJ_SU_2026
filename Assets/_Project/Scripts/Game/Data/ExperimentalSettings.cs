using System;
using Fortuna.Core.Match;
using UnityEngine;

namespace Fortuna.Game.Data
{
    /// <summary>Профиль механик FIXES_v2: сравнивать «как было» и «всё новое» в один клик.</summary>
    public enum MechanicsProfile
    {
        [Tooltip("Все новые механики выключены — игра по правилам до FIXES_v2.")]
        Classic,
        [Tooltip("Все новые механики включены (числа и режимы — из настроек ниже).")]
        Experimental,
        [Tooltip("Каждая галочка ниже действует сама по себе.")]
        Custom,
        [Tooltip("Основной: Classic + выбранные механики (ExperimentalRules.WithClassic2). Числа — из настроек ниже.")]
        Classic2,
    }

    /// <summary>
    /// Переключатели и числа механик FIXES_v2 в Inspector. В ядро уходят как ExperimentalRules
    /// с учётом профиля: Classic выключает всё, Experimental включает всё, Custom — как отмечено.
    /// </summary>
    [Serializable]
    public sealed class ExperimentalSettings
    {
        [Header("Буря (конец боя)")]
        [Tooltip("С раунда боя N (раунд = ход обоих) в конце раунда оба генерала получают урон: 1, 2, 3…")]
        public bool Storm;
        [Min(1)] public int StormStartRound = 12;
        [Min(0)] public int StormFirstDamage = 1;
        [Min(0)] public int StormDamageStep = 1;

        [Header("Сужение поля")]
        [Tooltip("Убирает обе крайние колонки: 5×9 → 5×7 → 5×5. Клетки подсвечиваются за раунд до исчезновения.")]
        public bool Shrink;
        [Range(0, 2)] public int ShrinkCount = 2;
        [Min(1)] public int ShrinkRound1 = 12;
        [Min(1)] public int ShrinkRound2 = 14;
        [Tooltip("Что с юнитом на исчезающей клетке: сдвиг, урон (выжил — сдвиг) или гибель (генерал не гибнет, сдвигается).")]
        public ShrinkMode ShrinkMode = ShrinkMode.Shift;
        [Min(0)] public int ShrinkDamage = 2;

        [Header("Маг и возврат карт")]
        [Tooltip("Карта юнита возвращается в колоду, только когда её юнит погиб. В руке может быть меньше 4 карт.")]
        public bool ReturnUnitCardOnDeath;
        [Tooltip("Маг призывает меньше миньонов (число ниже).")]
        public bool MageFewerMinions;
        [Min(0)] public int MageMinionCount = 2;
        [Tooltip("Миньоны мага действуют со следующего своего хода.")]
        public bool MinionsWait;
        [Tooltip("Миньоны только на свободных клетках креста; занятые не заменяются.")]
        public bool MageCrossOnly;

        [Header("Бой")]
        [Tooltip("Лечение поднимает HP выше максимума на потолок ниже (кроме генералов).")]
        public bool Overheal;
        [Min(0)] public int OverhealCap = 3;
        [Tooltip("Убил атакой и выжил — занимает клетку убитого.")]
        public bool OccupyKilledCell;
        [Tooltip("Стан не действует на генералов.")]
        public bool StunSparesGenerals;
        [Tooltip("Сумма бафов атаки юнита не больше потолка ниже.")]
        public bool BuffAttackLimit;
        [Min(1)] public int BuffAttackCap = 3;

        [Header("Аукцион")]
        [Tooltip("FromZero — ставка набирается с нуля каждый ход торгов; KeepMyLast — в пределах лота с моей прошлой ставки.")]
        public BidMode BidMode = BidMode.FromZero;
        [Tooltip("Карта лота лежит рубашкой вверх, виден только тип; открывается обоим после продажи.")]
        public bool SecretLots;
        [Min(0)] public int SecretLotCount = 1;

        [Header("Рост по раундам")]
        [Tooltip("Раунд 2 и 3: больше монет, стартовой и максимальной маны; проигравшему прошлый раунд — бонус.")]
        public bool RoundGrowth;
        [Min(0)] public int CoinsPerRound = 4;
        [Min(0)] public int StartManaPerRound = 1;
        [Min(0)] public int MaxManaPerRound = 1;
        [Tooltip("0 — без бонуса.")]
        [Min(0)] public int LoserBonusCoins = 3;

        [Header("Перки между раундами")]
        [Tooltip("Проигравший раунд выбирает 1 из N случайных перков на следующий раунд.")]
        public bool Perks;
        [Min(1)] public int PerkChoices = 3;
        [Tooltip("Казна: монеты на аукцион.")]
        [Min(0)] public int TreasuryCoins = 4;
        [Tooltip("Разгон: мана на старте.")]
        [Min(0)] public int RushMana = 1;
        [Tooltip("Крепость: HP генерала.")]
        [Min(0)] public int FortressHp = 5;
        [Tooltip("Сноровка: скидка на первую способность.")]
        [Min(0)] public int KnackDiscount = 1;

        [Header("Интерфейс (правил не меняет)")]
        [Tooltip("Предпросмотр урона, ☠ и контратаки при наведении.")]
        public bool DamagePreview;
        [Tooltip("Клик по врагу: юнит сам подходит и бьёт.")]
        public bool OneClickAttack;
        [Tooltip("Наведение увеличивает карту в руке.")]
        public bool CardZoom;
        [Tooltip("Кнопка показывает 7 карт соперника.")]
        public bool OpponentDeckButton;
        [Tooltip("Крупные цифры, тряска, пауза на убийстве, счётчик серии, звук.")]
        public bool GameFeel;

        /// <summary>Правила ядра с учётом профиля.</summary>
        public ExperimentalRules ToRules(MechanicsProfile profile)
        {
            var rules = new ExperimentalRules
            {
                Storm = Storm, StormStartRound = StormStartRound, StormFirstDamage = StormFirstDamage, StormDamageStep = StormDamageStep,
                Shrink = Shrink, ShrinkCount = ShrinkCount, ShrinkRound1 = ShrinkRound1, ShrinkRound2 = ShrinkRound2,
                ShrinkMode = ShrinkMode, ShrinkDamage = ShrinkDamage,
                ReturnUnitCardOnDeath = ReturnUnitCardOnDeath, MageFewerMinions = MageFewerMinions, MageMinionCount = MageMinionCount,
                MinionsWait = MinionsWait, MageCrossOnly = MageCrossOnly,
                Overheal = Overheal, OverhealCap = OverhealCap, OccupyKilledCell = OccupyKilledCell, StunSparesGenerals = StunSparesGenerals,
                BuffAttackLimit = BuffAttackLimit, BuffAttackCap = BuffAttackCap,
                BidMode = BidMode, SecretLots = SecretLots, SecretLotCount = SecretLotCount,
                RoundGrowth = RoundGrowth, CoinsPerRound = CoinsPerRound, StartManaPerRound = StartManaPerRound,
                MaxManaPerRound = MaxManaPerRound, LoserBonusCoins = LoserBonusCoins,
                Perks = Perks, PerkChoices = PerkChoices, TreasuryCoins = TreasuryCoins, RushMana = RushMana,
                FortressHp = FortressHp, KnackDiscount = KnackDiscount,
                DamagePreview = DamagePreview, OneClickAttack = OneClickAttack, CardZoom = CardZoom,
                OpponentDeckButton = OpponentDeckButton, GameFeel = GameFeel,
            };
            switch (profile)
            {
                case MechanicsProfile.Classic: return rules.WithAllOff();
                case MechanicsProfile.Experimental: return rules.WithAllOn();
                case MechanicsProfile.Classic2: return rules.WithClassic2();
                default: return rules;
            }
        }
    }
}
