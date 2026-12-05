using UnityEngine;

namespace Fortuna.Game.Config
{
    /// <summary>
    /// Все звуки игры в одном месте. Каждая категория — список клипов: при срабатывании берётся случайный,
    /// одинаковый подряд не повторяется. Пустой список — звука нет. Громкости эффектов и музыки — отдельно.
    /// Числа и клипы — только здесь (Assets/_Project/Data/SoundConfig.asset).
    /// </summary>
    [CreateAssetMenu(fileName = "SoundConfig", menuName = "Fortuna/Sound Config")]
    public sealed class SoundConfig : ScriptableObject
    {
        [Header("Громкость")]
        [Range(0f, 1f)] public float EffectsVolume = 0.8f;
        [Range(0f, 1f)] public float MusicVolume = 0.35f;
        public bool Mute;

        [Header("Музыка / фон")]
        [Tooltip("Фоновая музыка матча (зацикливается). Пусто — музыки нет.")]
        public AudioClip Music;

        [Header("Интерфейс")]
        [Tooltip("Курсор навели на кнопку или карту в руке.")]
        public AudioClip[] UiHover;
        [Tooltip("Клик по кнопке (кроме +1/+2/+5, Поставить, Пас, у них свои звуки).")]
        public AudioClip[] UiClick;

        [Tooltip("Кнопка «Cards» в бою: панель карт открылась.")]
        public AudioClip[] PanelOpen;
        [Tooltip("Панель карт закрылась.")]
        public AudioClip[] PanelClose;
        [Tooltip("Наведение на карту в панели карт (увеличение).")]
        public AudioClip[] CardPreview;

        [Header("Аукцион")]
        [Tooltip("Ставка поставлена («Поставить», у обеих сторон): звук оплаты.")]
        public AudioClip[] Bid;
        [Tooltip("Нажатие +1 / +2 / +5: монета.")]
        public AudioClip[] BidAdd;
        [Tooltip("Пас (кнопка).")]
        public AudioClip[] Pass;
        [Tooltip("Перемешивание карт перед торгами.")]
        public AudioClip[] Shuffle;
        [Tooltip("Добавляется к Shuffle одновременно: объём шороха карт.")]
        public AudioClip[] ShuffleLayer;
        public AudioClip[] Buy;
        public AudioClip[] LotOpen;

        [Header("Карты")]
        [Tooltip("Карта взята в руку или добрана.")]
        public AudioClip[] CardDraw;
        [Tooltip("Юнит выставлен на поле.")]
        public AudioClip[] CardPlay;
        [Tooltip("Способность разыграна.")]
        public AudioClip[] Spell;

        [Tooltip("Карта выбрана в руке (клик).")]
        public AudioClip[] CardPick;

        [Header("Бой")]
        [Tooltip("Начался ход (любой стороны).")]
        public AudioClip[] TurnStart;
        [Tooltip("Баф атаки.")]
        public AudioClip[] Buff;
        [Tooltip("Предупреждение: край поля скоро исчезнет.")]
        public AudioClip[] ShrinkWarn;
        [Tooltip("Края поля исчезли.")]
        public AudioClip[] BoardShrink;
        [Tooltip("Шаг обычного юнита.")]
        public AudioClip[] Step;
        [Tooltip("Генерал прошёл 1 клетку.")]
        public AudioClip[] GeneralStepShort;
        [Tooltip("Генерал прошёл 2 клетки и больше.")]
        public AudioClip[] GeneralStepLong;
        [Tooltip("Юнит призван на поле (не генерал).")]
        public AudioClip[] Spawn;
        [Tooltip("Урон от способности (огненный шар и т. п.). Атака юнита — Hit.")]
        public AudioClip[] SpellImpact;
        public AudioClip[] Attack;
        public AudioClip[] Hit;
        public AudioClip[] Death;
        public AudioClip[] Heal;
        public AudioClip[] Stun;

        [Header("Итоги раунда и матча")]
        public AudioClip[] IncubatorBreak;
        public AudioClip[] RoundWin;
        public AudioClip[] RoundLose;
        public AudioClip[] MatchWin;
        public AudioClip[] MatchLose;
    }
}
