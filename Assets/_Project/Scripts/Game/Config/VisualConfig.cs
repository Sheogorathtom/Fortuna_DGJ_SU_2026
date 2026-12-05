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
        [Tooltip("Материал инкубатора (Incubator_Albedo + Incubator_Emission, светится). Пусто — IncubatorTexture. Стекло не заменяется.")]
        public Material IncubatorMaterial;
        [Tooltip("Поворот модели инкубатора вокруг вертикали, градусы.")]
        public float IncubatorYaw = 180f;
        [Tooltip("Первый инкубатор слева от доски (локально к центру доски). Ряд идёт вдоль Z.")]
        public Vector3 IncubatorOrigin = new Vector3(-5.8f, 0f, -0.55f);
        [Tooltip("Шаг между инкубаторами вдоль Z; отрицательный — первый сверху, дальше вниз.")]
        public float IncubatorSpacing = -1.3f;
        [Tooltip("X ряда инкубаторов в бою (на аукционе — X из IncubatorOrigin): в бою кадр уже, ряд ближе к доске.")]
        public float IncubatorBattleX = -6.3f;
        [Tooltip("Размер инкубаторов на столе (модель маленькая, 0.5 м).")]
        [Min(0.1f)] public float IncubatorScale = 2.2f;
        [Tooltip("Цвет подсветки активного инкубатора снизу.")]
        public Color IncubatorGlowColor = new Color(1f, 0.72f, 0.3f, 1f);

        [Header("Карты (вид, только картинка и текст)")]
        [Tooltip("Цвет всех надписей и схемы области на карте.")]
        public Color CardInkColor = Color.black;
        [Tooltip("Только для руки в бою: доля ширины текстуры, занятая лицом карты (левая часть; правая — рубашка). Аукцион это не читает — его тайлинг в материале.")]
        [Range(0.3f, 1f)] public float CardArtFrontWidth = 0.487f;
        [Tooltip("Аукцион: смещение по X для рубашки карты (правая половина текстуры начинается с 0.5).")]
        [Range(0f, 1f)] public float CardArtBackOffsetX = 0.5f;
        [Tooltip("Шрифт надписей на картах аукциона (TMP). Пусто — шрифт TMP по умолчанию.")]
        public TMPro.TMP_FontAsset CardFont;
        [Tooltip("Рубашка колоды и карт на аукционе: Card_Back (картинка, правая половина текстуры). Пусто — старый рисунок.")]
        public Material CardBackMaterial;
        [Tooltip("Картинка для каждого Id карты. Нет записи — карта рисуется на бумаге, как раньше.")]
        public List<CardArtEntry> CardArt = new List<CardArtEntry>();

        public Texture2D ArtFor(string id)
        {
            foreach (var entry in CardArt)
                if (entry != null && entry.Id == id && entry.Art != null) return entry.Art;
            return null;
        }

        /// <summary>Материал лица карты для аукциона (Assets/_Project/Art/Cards/Materials). Нет записи — null.</summary>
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

        [Header("UI: спрайты из Assets/Assets/UI (9-slice, тонируются цветом элемента)")]
        [Tooltip("Подложка всех окон, плашек и кнопок (panel-000). Пусто — плоский цвет.")]
        public Sprite UiPanel;
        [Tooltip("Декоративная рамка поверх панели (panel-border-000). Пусто — без рамки.")]
        public Sprite UiFrame;
        [Tooltip("Разделитель внутри плашек (divider-000). Пусто — без разделителя.")]
        public Sprite UiDivider;
        [Tooltip("Цвет рамки поверх панели.")]
        public Color UiFrameColor = new Color(0.35f, 0.22f, 0.12f, 1f);
        [Tooltip("Во сколько раз крупнее рисуются спрайты UI (орнамент рамки). 1 — как в паке, 2 — заметно крупнее.")]
        [Range(0.5f, 4f)] public float UiSpriteScale = 2f;
        [Tooltip("Цвет рамки кнопок (золото по умолчанию): кнопки темнее плашек, рамка читается.")]
        public Color UiButtonFrameColor = new Color(0.92f, 0.72f, 0.32f, 1f);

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
        public string LeftName = "You";
        public string RightName = "Devil";

        [Header("Анимации (общий скелет Kenney Mini Characters)")]
        public AnimationClip Idle;
        public AnimationClip Walk;
        public AnimationClip Attack;
        public AnimationClip Die;

        [Header("Значки и всплывающие числа")]
        public Color AttackBadgeColor = new Color(1f, 0.85f, 0.2f);
        public Color HpBadgeColor = new Color(1f, 0.3f, 0.3f);
        [Header("Вступление и меню (дьявол)")]
        [Tooltip("3 кадра головы дьявола: рот чередует их, пока он говорит.")] public Sprite[] DevilFrames;
        public Sprite VesselSprite;
        public Sprite VesselBrokenSprite;
        [Tooltip("Играет один раз в начале каждой строки монолога.")] public AudioClip DevilVoice;
        [Range(0f, 1f)] public float DevilVoiceVolume = 0.8f;
        public Color DialogueBoxColor = new Color(0.32f, 0.04f, 0.05f, 0.96f);
        public Color DialogueTextColor = new Color(0.97f, 0.9f, 0.82f);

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
        [Tooltip("Текстура дерева столешницы (Assets/Assets/Wood). Пусто — однотонный TableColor.")]
        public Texture2D TableTexture;
        [Tooltip("Сколько метров стола занимает одно повторение текстуры.")]
        [Min(0.5f)] public float TableTextureTile = 4f;
        [Tooltip("На сколько стол длиннее по краям слева и справа (в метрах, суммарно).")]
        [Min(0f)] public float TableExtraWidth = 8f;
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

        [Header("Юниты: цвет стороны")]
        [Tooltip("Насколько модель юнита окрашена в цвет стороны (синий/красный). 0 — цвета модели без изменений.")]
        [Range(0f, 1f)] public float SideTintStrength = 0.4f;
        [Tooltip("Слабое свечение модели цветом стороны, чтобы тёмные модели читались. 0 — выключено.")]
        [Range(0f, 1f)] public float SideGlowStrength = 0.25f;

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
        [Tooltip("Картинка лица карты (PNG из Assets/Assets/Cards) — для руки в бою.")]
        public Texture2D Art;
        [Tooltip("Материал этой карты на аукционе. Тайлинг меняется в самом .mat, а не в коде.")]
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
