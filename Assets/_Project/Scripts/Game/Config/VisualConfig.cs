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
    public sealed class UnitVisual
    {
        public string DefinitionId;
        public GameObject LeftModel;
        public GameObject RightModel;
        [Min(0.1f)] public float Scale = 1f;
    }
}
