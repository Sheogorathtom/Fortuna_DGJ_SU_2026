using System;
using System.Collections.Generic;
using Fortuna.Core;
using UnityEngine;

namespace Fortuna.Game.Config
{
    /// <summary>
    /// Всё, что касается внешнего вида, — в одном ассете. Модели, цвета, плитки и тайминги
    /// меняются в инспекторе без правки кода. Новый тип юнита = новая строка в Units.
    /// </summary>
    [CreateAssetMenu(fileName = "VisualConfig", menuName = "Fortuna/Visual Config")]
    public sealed class VisualConfig : ScriptableObject
    {
        [Header("Доска")]
        public GameObject TileA;
        public GameObject TileB;
        [Min(0.1f)] public float CellSize = 1f;
        [Tooltip("Полупрозрачная заливка клеток в шахматном порядке; зазор между ними даёт линии сетки.")]
        public Color CellTintA = new Color(1f, 1f, 1f, 0.12f);
        public Color CellTintB = new Color(0f, 0f, 0f, 0.08f);
        [Range(0.5f, 1f)] public float CellInset = 0.93f;
        [Header("Стены и инкубаторы (только вид)")]
        [Tooltip("Модели стен (4 шт.): ставятся сзади и по бокам доски, одинаковые не рядом. Спереди стен нет.")]
        public List<GameObject> WallModels = new List<GameObject>();
        [Min(0f)] public float WallGap = 0f;
        [Tooltip("Масштаб стен (уменьшены относительно модели).")]
        [Range(0.1f, 1f)] public float WallScale = 0.5f;
        [Tooltip("Целый инкубатор — по одному на жизнь (жизни = WinsNeeded); при проигранном раунде один заменяется сломанным.")]
        public GameObject IncubatorModel;
        public GameObject IncubatorBrokenModel;
        [Tooltip("Все звуки игры и громкости (SoundConfig.asset). Пусто — игра без звука.")]
        public SoundConfig Sounds;
        [Tooltip("Текстура инкубаторов (бесшовная). Если пусто — материалы модели без изменений.")]
        public Texture2D IncubatorTexture;
        [Tooltip("Первый инкубатор слева от доски (локально к центру доски). Ряд идёт вдоль Z.")]
        public Vector3 IncubatorOrigin = new Vector3(-5.8f, 0f, -0.55f);
        [Min(0.1f)] public float IncubatorSpacing = 1.1f;

        [Header("Карты (вид, только картинка и текст)")]
        [Tooltip("Свет лампы над столом: сверху карта светлее, снизу темнее (0 — выключено, 1 — сильно).")]
        [Range(0f, 1f)] public float CardLampStrength = 0.5f;
        [Tooltip("Цвет всех надписей и схемы области на карте.")]
        public Color CardInkColor = Color.black;
        [Tooltip("Доля ширины текстуры, занятая лицом карты (левая часть; правая — рубашка).")]
        [Range(0.3f, 1f)] public float CardArtFrontWidth = 0.487f;
        [Tooltip("Картинка для каждого Id карты. Нет записи — карта рисуется на бумаге, как раньше.")]
        public List<CardArtEntry> CardArt = new List<CardArtEntry>();
        [Tooltip("Модель карты (префаб из card.fbx): плоская карта, на которую ложится материал лица.")]
        public GameObject CardModel;
        [Tooltip("Материал рубашки карты (правая половина текстуры). Один на все карты.")]
        public Material CardBackMaterial;
        [Tooltip("Поворот модели карты внутри лица (градусы X/Y/Z). Если лицо лежит не той стороной или повёрнуто — меняйте здесь.")]
        public Vector3 CardFaceModelRotation = new Vector3(-90f, 0f, 0f);
        [Tooltip("Поворот модели карты внутри рубашки (градусы X/Y/Z).")]
        public Vector3 CardBackModelRotation = new Vector3(-90f, 0f, 0f);
        [Tooltip("Угол переворота карты «рубашкой вверх» вокруг её продольной оси (0 — лицом вверх, 180 — рубашкой).")]
        [Range(-360f, 360f)] public float CardFaceDownRoll = 180f;
        [Tooltip("Поворот карты вокруг вертикали (Y), когда она лежит лицом вверх (лот). Меняет, куда смотрит текст.")]
        [Range(-360f, 360f)] public float CardFaceUpYaw = 180f;
        [Tooltip("Поворот карты вокруг вертикали (Y), когда она лежит рубашкой вверх (колода).")]
        [Range(-360f, 360f)] public float CardFaceDownYaw = 0f;

        public Texture2D ArtFor(string id)
        {
            foreach (var entry in CardArt)
                if (entry != null && entry.Id == id && entry.Art != null) return entry.Art;
            return null;
        }

        /// <summary>Материал лица карты (Assets/_Project/Art/Cards/Materials). Нет записи — null.</summary>
        public Material MaterialFor(string id)
        {
            foreach (var entry in CardArt)
                if (entry != null && entry.Id == id && entry.Material != null) return entry.Material;
            return null;
        }

        [Tooltip("Плитки доски из паков: светлая и тёмная клетка. Пусто — берутся цвета ниже.")]
        public Texture2D CellLightTexture;
        public Texture2D CellDarkTexture;
        public Color CellLightColor = new Color(0.9f, 0.86f, 0.76f);
        public Color CellDarkColor = new Color(0.14f, 0.12f, 0.1f);

        [Header("Подсветка клеток")]
        public Color HighlightMove = new Color(0.2f, 0.55f, 1f, 0.55f);
        public Color HighlightAttack = new Color(1f, 0.2f, 0.15f, 0.6f);
        public Color HighlightSummon = new Color(0.65f, 0.3f, 1f, 0.5f);
        public Color HighlightSelected = new Color(1f, 0.85f, 0.2f, 0.5f);
        public Color HighlightTarget = new Color(0.25f, 0.9f, 0.35f, 0.55f);
        public Color HighlightHover = new Color(1f, 1f, 1f, 0.3f);
        public Color HighlightPath = new Color(1f, 0.85f, 0.2f, 0.55f);
        [Tooltip("Область эффекта карты: превью при наведении и вспышка при розыгрыше.")]
        public Color HighlightArea = new Color(1f, 0.45f, 0.1f, 0.6f);

        [Header("Области ходов и выбора (итерация 2): заливка + общий контур")]
        [Tooltip("Ходы своего юнита — белый.")]
        public Color RegionOwnFill = new Color(1f, 1f, 1f, 0.28f);
        public Color RegionOwnOutline = new Color(1f, 1f, 1f, 0.95f);
        [Tooltip("Ходы вражеского юнита — красный.")]
        public Color RegionEnemyFill = new Color(1f, 0.18f, 0.12f, 0.3f);
        public Color RegionEnemyOutline = new Color(1f, 0.25f, 0.2f, 0.95f);
        [Tooltip("Выбор клетки призыва или цели способности — жёлтый.")]
        public Color RegionTargetFill = new Color(1f, 0.85f, 0.15f, 0.3f);
        public Color RegionTargetOutline = new Color(1f, 0.85f, 0.15f, 0.95f);
        [Tooltip("Клетки, куда попадёт способность (превью при наведении) — насыщенный жёлтый.")]
        public Color RegionAreaFill = new Color(1f, 0.75f, 0.05f, 0.55f);
        [Tooltip("Толщина контура в долях клетки.")]
        [Range(0.01f, 0.2f)] public float OutlineWidth = 0.05f;

        [Header("Сужение поля и скорость анимаций (FIXES_v2)")]
        [Tooltip("Подсветка колонок, которые исчезнут в конце раунда.")]
        public Color ShrinkWarningColor = new Color(1f, 0.15f, 0.1f, 0.45f);
        [Tooltip("Скорость анимаций боя по умолчанию: 1x, 2x или 3x. Правил не меняет; кнопка на экране переключает.")]
        [Range(1, 3)] public int DefaultAnimationSpeed = 1;
        [Tooltip("Во сколько раз ускоряется текущая анимация по клику (пропуск).")]
        [Range(4f, 40f)] public float SkipSpeed = 16f;

        [Header("Показ разыгранной карты (итерация 2, §2.3)")]
        [Tooltip("Сколько карта держится крупным планом перед эффектом (сек). Клик или клавиша — пропустить.")]
        [Range(0f, 5f)] public float CardShowcaseSeconds = 1.5f;
        [Tooltip("Подлёт и уход карты (сек).")]
        [Range(0.05f, 1f)] public float CardShowcaseFlySeconds = 0.3f;
        [Tooltip("Во сколько раз карта крупнее карты в руке.")]
        [Range(1f, 4f)] public float CardShowcaseScale = 2.2f;
        [Tooltip("Затемнение экрана под картой.")]
        public Color CardShowcaseBackdrop = new Color(0f, 0f, 0f, 0.45f);

        [Header("Стрелка пути")]
        public Color ArrowColor = new Color(1f, 1f, 1f, 0.95f);
        [Tooltip("Толщина линии в долях клетки.")]
        [Range(0.02f, 0.5f)] public float ArrowWidth = 0.14f;
        [Tooltip("Ширина и длина наконечника в долях клетки.")]
        [Range(0.1f, 1f)] public float ArrowHeadSize = 0.4f;

        [Header("Рука и кнопки")]
        public Color CardUnitColor = new Color(0.2f, 0.3f, 0.45f);
        public Color CardSpellColor = new Color(0.4f, 0.22f, 0.45f);
        public Color CardSelectedColor = new Color(1f, 0.85f, 0.2f);
        public Color ManaColor = new Color(0.2f, 0.5f, 0.95f);
        public Color EndTurnColor = new Color(0.9f, 0.6f, 0.15f);
        public Color SecondaryButtonColor = new Color(0.3f, 0.35f, 0.45f);

        [Header("Юниты (DefinitionId → модель по сторонам)")]
        public List<UnitVisual> Units = new List<UnitVisual>();
        [Tooltip("Модель, если для DefinitionId нет записи.")]
        public GameObject FallbackModel;

        [Header("Стороны")]
        public Color LeftColor = new Color(0.25f, 0.55f, 1f);
        public Color RightColor = new Color(1f, 0.3f, 0.25f);
        public string LeftName = "Игрок";
        public string RightName = "Бот";

        [Header("Анимации (общий скелет Kenney Mini Characters)")]
        public AnimationClip Idle;
        public AnimationClip Walk;
        public AnimationClip Attack;
        public AnimationClip Die;

        [Header("Значки и всплывающие числа")]
        public Color AttackBadgeColor = new Color(1f, 0.85f, 0.2f);
        public Color HpBadgeColor = new Color(1f, 0.3f, 0.3f);
        [Header("Game feel (FIXES_v2 §7.5, только при включённом переключателе)")]
        [Min(0f)] public float KillPauseSeconds = 0.3f;
        [Min(0.5f)] public float StreakSeconds = 2.5f;
        [Min(0f)] public float RoundResultDelay = 1.8f;
        [Range(0f, 1f)] public float GameFeelVolume = 0.4f;
        public bool GameFeelMute;
        [Tooltip("Красные края и сердцебиение: Буря идёт, а у генерала HP не больше этого.")] [Min(1)] public int GameFeelLowHp = 8;

        public Color DamageTextColor = new Color(1f, 0.35f, 0.3f);
        public Color HealTextColor = new Color(0.4f, 1f, 0.5f);
        public Color StunColor = new Color(1f, 0.9f, 0.3f);

        [Header("Тайминги (сек)")]
        [Min(0.01f)] public float MoveSecondsPerCell = 0.28f;
        [Min(0f)] public float SpawnSeconds = 0.3f;
        [Min(0f)] public float AttackLunge = 0.35f;
        [Min(0f)] public float HitSeconds = 0.25f;
        [Min(0f)] public float PopupSeconds = 0.9f;
        [Min(0f)] public float BannerSeconds = 0.8f;
        [Min(0f)] public float PauseBetweenActions = 0.15f;

        [Header("Аукцион: стол и карты")]
        public Color TableColor = new Color(0.2f, 0.12f, 0.07f);
        public Color TableFeltColor = new Color(0.13f, 0.08f, 0.05f);
        public Color PaperColor = new Color(0.85f, 0.72f, 0.5f);
        public Color PaperInkColor = new Color(0.2f, 0.11f, 0.05f);
        public Color CostBadgeColor = new Color(0.45f, 0.33f, 0.45f);
        public Color CardBackColor = new Color(0.24f, 0.11f, 0.07f);
        public Color CardBackOrnamentColor = new Color(0.85f, 0.6f, 0.25f);
        public Color CandleColor = new Color(0.92f, 0.85f, 0.65f);
        public Color CandleLightColor = new Color(1f, 0.68f, 0.32f);
        [Tooltip("Модель монеты (kenney_mini-dungeon/coin). Пусто — плоский цилиндр.")]
        public GameObject CoinModel;
        [Min(0.01f)] public float CoinScale = 0.6f;
        [Tooltip("Декор вокруг стола: модели из паков, позиция в координатах стола.")]
        public List<DecorItem> AuctionDecor = new List<DecorItem>();
        [Tooltip("Свечи на столе (позиции в координатах стола).")]
        public List<Vector3> CandlePositions = new List<Vector3>();

        [Header("Аукцион: тайминги (сек)")]
        [Min(0f)] public float ShuffleSeconds = 1.8f;
        [Min(0.01f)] public float CardMoveSeconds = 0.45f;
        [Min(0.01f)] public float CoinFlySeconds = 0.3f;
        [Min(0f)] public float AuctionPauseSeconds = 0.35f;

        public Color SideColor(PlayerId side) => side == PlayerId.Left ? LeftColor : RightColor;
        public string SideName(PlayerId side) => side == PlayerId.Left ? LeftName : RightName;

        public UnitVisual FindUnit(string definitionId)
        {
            foreach (var unit in Units)
                if (unit != null && unit.DefinitionId == definitionId) return unit;
            return null;
        }

        public GameObject GetModel(string definitionId, PlayerId side)
        {
            var visual = FindUnit(definitionId);
            if (visual == null) return FallbackModel;
            var model = side == PlayerId.Left ? visual.LeftModel : visual.RightModel;
            return model != null ? model : visual.LeftModel != null ? visual.LeftModel : FallbackModel;
        }
    }

    [Serializable]
    public sealed class CardArtEntry
    {
        public string Id;
        [Tooltip("Картинка лица карты (PNG из Assets/Assets/Cards).")]
        public Texture2D Art;
        [Tooltip("Материал этой карты: по нему карта выглядит на столе и в модели. Меняется здесь или в самом .mat.")]
        public Material Material;
    }

    public sealed class DecorItem
    {
        public GameObject Model;
        public Vector3 Position;
        public float RotationY;
        [Min(0.01f)] public float Scale = 1f;
    }

    [Serializable]
    public sealed class UnitVisual
    {
        public string DefinitionId;
        public GameObject LeftModel;
        public GameObject RightModel;
        [Min(0.1f)] public float Scale = 1f;
        [Tooltip("Оттенок модели (умножение): различает типы юнитов на одной модели — рыцари игрока, зомби бота.")]
        public Color LeftTint = Color.white;
        public Color RightTint = Color.white;

        public Color Tint(PlayerId side) => side == PlayerId.Left ? LeftTint : RightTint;
    }
}
