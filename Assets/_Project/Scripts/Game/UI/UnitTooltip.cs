using Fortuna.Core;
using Fortuna.Game.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>Подсказка по юниту под курсором: имя, сторона, ATK/HP, ход и что он может сделать сейчас.</summary>
    public sealed class UnitTooltip : MonoBehaviour
    {
        private static readonly Vector2 Size = new Vector2(330, 118);

        private VisualConfig _config;
        private GameRules _rules;
        private RectTransform _rect;
        private RectTransform _canvas;
        private TextMeshProUGUI _text;
        private Image _background;

        public static UnitTooltip Create(Transform canvas, VisualConfig config, GameRules rules)
        {
            var background = UiFactory.Panel("UnitTooltip", canvas, Vector2.zero, new Vector2(0f, 0f), Vector2.zero, Size, new Color(0.06f, 0.07f, 0.12f, 0.92f));
            background.raycastTarget = false;
            var tooltip = background.gameObject.AddComponent<UnitTooltip>();
            tooltip._config = config;
            tooltip._rules = rules;
            tooltip._rect = background.rectTransform;
            tooltip._canvas = (RectTransform)canvas;
            tooltip._background = background;
            tooltip._text = UiFactory.FillText("Text", background.transform, 24, TextAlignmentOptions.TopLeft, 12f);
            background.gameObject.SetActive(false);
            return tooltip;
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        public void Show(Unit unit, GameState state, Vector2 screenPosition)
        {
            string name = unit.IsGeneral ? "Генерал"
                : _rules.Cards.TryGet(unit.DefinitionId, out var card) ? card.DisplayName : unit.DefinitionId;
            var sideColor = ColorUtility.ToHtmlStringRGB(_config.SideColor(unit.Owner));

            _text.text =
                $"<b>{name}</b>  <color=#{sideColor}>{_config.SideName(unit.Owner)}</color>\n" +
                $"ATK {unit.Attack}   HP {unit.Hp}/{unit.MaxHp}   Ход {unit.MoveRange}\n" +
                $"<size=20><color=#BBBBBB>{Status(unit, state)}</color></size>";
            _background.color = new Color(0.06f, 0.07f, 0.12f, 0.92f);

            // Экран → координаты канваса, подсказка справа-сверху от курсора, не вылезая за край.
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, screenPosition, null, out var local);
            var canvasSize = _canvas.rect.size;
            var position = local + canvasSize * 0.5f + new Vector2(24f, 24f);
            position.x = Mathf.Min(position.x, canvasSize.x - Size.x - 8f);
            position.y = Mathf.Min(position.y, canvasSize.y - Size.y - 8f);
            _rect.anchoredPosition = position;

            _rect.SetAsLastSibling();
            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }

        private static string Status(Unit unit, GameState state)
        {
            if (unit.IsStunned) return $"Оглушён: пропускает ходов — {unit.StunnedTurns} (отвечает на атаку)";
            if (state.CurrentPlayer != unit.Owner) return "Ждёт своего хода";
            if (unit.IsSummoningSick) return "Только что призван — действует со следующего хода";
            if (unit.CanMove) return "Может ходить и атаковать";
            if (unit.CanAttack) return "Может атаковать";
            return "Уже действовал в этот ход";
        }
    }
}
