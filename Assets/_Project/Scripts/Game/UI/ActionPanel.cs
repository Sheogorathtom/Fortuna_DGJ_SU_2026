using System;
using Fortuna.Game.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.UI
{
    /// <summary>Кнопки хода («Дальше», «Заменить», «Без цели») и подсказка над рукой.</summary>
    public sealed class ActionPanel : MonoBehaviour
    {
        private Button _endTurn;
        private Button _replace;
        private Button _skipTarget;
        private TextMeshProUGUI _prompt;

        public event Action EndTurnClicked;
        public event Action ReplaceClicked;
        public event Action SkipTargetClicked;

        public static ActionPanel Create(Transform canvas, VisualConfig config)
        {
            var root = UiFactory.Rect("Actions", canvas, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            var panel = root.gameObject.AddComponent<ActionPanel>();
            panel.Build(config);
            return panel;
        }

        private void Build(VisualConfig config)
        {
            var bottomRight = new Vector2(1f, 0f);
            _endTurn = UiFactory.Button("End Turn", transform, bottomRight, bottomRight, new Vector2(-40, 40), new Vector2(260, 100),
                config.EndTurnColor, "Дальше", 40);
            _replace = UiFactory.Button("Replace", transform, bottomRight, bottomRight, new Vector2(-40, 160), new Vector2(260, 64),
                config.SecondaryButtonColor, "Заменить карту", 28);
            _skipTarget = UiFactory.Button("Skip Target", transform, bottomRight, bottomRight, new Vector2(-40, 236), new Vector2(260, 64),
                config.SecondaryButtonColor, "Без цели", 28);

            _endTurn.onClick.AddListener(() => EndTurnClicked?.Invoke());
            _replace.onClick.AddListener(() => ReplaceClicked?.Invoke());
            _skipTarget.onClick.AddListener(() => SkipTargetClicked?.Invoke());

            _prompt = UiFactory.Text("Prompt", transform, new Vector2(0.5f, 0f), new Vector2(0, 300), new Vector2(1200, 50), 30, TextAlignmentOptions.Center);
            _prompt.color = new Color(1f, 1f, 1f, 0.9f);
        }

        public void Refresh(bool canEndTurn, bool canReplace, bool canSkipTarget, string prompt)
        {
            _endTurn.interactable = canEndTurn;
            _replace.gameObject.SetActive(canReplace);
            _skipTarget.gameObject.SetActive(canSkipTarget);
            _prompt.text = prompt;
        }
    }
}
