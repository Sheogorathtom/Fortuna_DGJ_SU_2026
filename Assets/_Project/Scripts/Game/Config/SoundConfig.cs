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

        [Header("Аукцион")]
        public AudioClip[] Bid;
        public AudioClip[] Pass;
        public AudioClip[] Buy;
        public AudioClip[] LotOpen;

        [Header("Карты")]
        [Tooltip("Карта взята в руку или добрана.")]
        public AudioClip[] CardDraw;
        [Tooltip("Юнит выставлен на поле.")]
        public AudioClip[] CardPlay;
        [Tooltip("Способность разыграна.")]
        public AudioClip[] Spell;

        [Header("Бой")]
        public AudioClip[] Step;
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
