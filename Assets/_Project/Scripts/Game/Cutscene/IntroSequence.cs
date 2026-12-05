using System.Collections;
using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Core.Cards;
using Fortuna.Core.Match;
using Fortuna.Game.Config;
using Fortuna.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Fortuna.Game.Cutscene
{
    /// <summary>
    /// Меню игры и вступительная сцена: чёрный экран, из тьмы проступает голова дьявола, снизу выезжает тёмно-красное окно
    /// с монологом. Пробел — дальше (первое нажатие дописывает строку), Esc — пропустить всё. Рот дьявола чередует 3 кадра,
    /// пока печатается строка; голос играет один раз в начале каждой строки. В конце — веер карт на чёрном.
    /// Рисует поверх сцены на собственном холсте; управляющий код только вызывает Run и затем FadeOut.
    /// </summary>
    public sealed class IntroSequence
    {
        /// <summary>После «Играть снова» меню и вступление пропускаются.</summary>
        public static bool SkipNext;

        private static readonly string[] Lines =
        {
            "Well, well, traveler... You wandered the dark for so long. And now you are caught.",
            "I could kill you right here. But that is dull. Let us play a game instead.",
            "The rules are simple. Win, and you walk out of here alive. Lose, and you become mine.",
            "I have split your soul into three parts and sealed each in its own vessel. Behold them.",
            "Win at least two rounds out of three, and your soul is saved.",
            "But every round you lose cracks a vessel. When it bursts, your soul spills out and becomes one of my servants: a faceless imp with empty eyes. I could use more hands.",
            "First, the auction. Twenty coins, fourteen cards, seven for each of us. Whoever bids higher takes the card.",
            "Then, battle on the board. The side whose general still stands wins. Here are the cards at stake...",
            "Let the game begin!",
        };

        private const int VesselsFrom = 3, BrokenAt = 5, FanAt = 7;

        private readonly MonoBehaviour _host;
        private readonly VisualConfig _config;
        private readonly CardCatalog _catalog;
        private readonly MatchRules _rules;
        private GameObject _root;
        private Image _black;
        private RectTransform _stage;
        private Image _devil;
        private RectTransform _devilRect;
        private readonly Image[] _vessels = new Image[3];
        private RectTransform _box;
        private TextMeshProUGUI _text;
        private TextMeshProUGUI _hint;
        private AudioSource _audio;
        private bool _skipAll;
        private bool _speaking;
        private float _floatAmount = 1f;
        private Vector2 _devilBase = new Vector2(0, 150);
        private float _devilSize = 640f;

        public IntroSequence(MonoBehaviour host, VisualConfig config, CardCatalog catalog, MatchRules rules = null)
        {
            _rules = rules;
            _host = host;
            _config = config;
            _catalog = catalog;
        }

        // ---------- Сборка ----------

        private void Build()
        {
            _root = new GameObject("IntroOverlay");
            _root.transform.SetParent(_host.transform, false);
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = _root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            _root.AddComponent<GraphicRaycaster>();
            _audio = _root.AddComponent<AudioSource>();
            _audio.playOnAwake = false;

            _black = UiFactory.Overlay("Black", _root.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Color.black);
            Stretch(_black.rectTransform);
            _stage = UiFactory.Rect("Stage", _root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(_stage);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private Image Picture(string name, Sprite sprite, Vector2 size, Vector2 position)
        {
            var image = UiFactory.Rect(name, _stage, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        // ---------- Меню ----------

        /// <summary>Главное меню. Возвращает true — «Играть», false — «Выйти» (выход уже вызван).</summary>
        public IEnumerator RunMenu(System.Action<bool> done)
        {
            Build();
            _devil = Picture("Devil", Frame(0), new Vector2(900, 900), new Vector2(0, 40));
            _devilRect = _devil.rectTransform;
            _devil.color = new Color(1f, 1f, 1f, 0f);

            var center = new Vector2(0.5f, 0.5f);
            var title = UiFactory.Text("Title", _stage, center, new Vector2(0, 300), new Vector2(1400, 200), 170, TextAlignmentOptions.Center);
            title.text = "FORTUNA";
            title.fontStyle = FontStyles.Bold;
            title.color = new Color(0.85f, 0.12f, 0.1f);
            var subtitle = UiFactory.Text("Subtitle", _stage, center, new Vector2(0, 190), new Vector2(1400, 70), 40, TextAlignmentOptions.Center);
            subtitle.text = "A game for your soul";
            subtitle.color = new Color(0.85f, 0.75f, 0.65f);

            int choice = 0; // 0 — ждём, 1 — играть, 2 — выйти
            RulesPanel rules = null;
            var play = MenuButton("Play", new Vector2(0, -40), () => choice = 1);
            var rulesButton = MenuButton("Rules", new Vector2(0, -170), () => rules?.Open());
            var quit = MenuButton("Quit", new Vector2(0, -300), () => choice = 2);
            if (_rules != null) rules = RulesPanel.Create(_root.transform, _config, _rules); // поверх меню, закрыто
            else rulesButton.gameObject.SetActive(false);
            var group = _stage.gameObject.AddComponent<CanvasGroup>();

            for (float t = 0f; t < 1f && choice == 0; t += Time.unscaledDeltaTime / 1.6f)
            {
                _black.color = new Color(0f, 0f, 0f, 1f);
                _devil.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 0.28f, t));
                group.alpha = Mathf.SmoothStep(0f, 1f, t);
                yield return null;
            }
            _devil.color = new Color(1f, 1f, 1f, 0.28f);
            group.alpha = 1f;

            while (choice == 0)
            {
                var k = Keyboard.current;
                if (k != null && (rules == null || !rules.IsOpen) && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) choice = 1;
                _devilRect.anchoredPosition = new Vector2(0, 40 + Mathf.Sin(Time.unscaledTime * 1.1f) * 14f);
                yield return null;
            }

            if (choice == 2)
            {
                Quit();
                done(false);
                yield break;
            }
            play.interactable = quit.interactable = rulesButton.interactable = false;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.5f)
            {
                group.alpha = 1f - t;
                _devil.color = new Color(1f, 1f, 1f, 0.28f * (1f - t));
                yield return null;
            }
            Object.Destroy(_root);
            _root = null;
            _devil = null;
            _devilRect = null;
            done(true);
        }

        private Button MenuButton(string label, Vector2 position, System.Action click)
        {
            var button = UiFactory.Button(label, _stage, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(520, 100),
                _config.DialogueBoxColor, label, 52);
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.color = _config.DialogueTextColor;
            button.onClick.AddListener(() => click());
            return button;
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- Вступление ----------

        /// <summary>Играет монолог. Возвращается с чёрным экраном — дальше вызывающий делает FadeOut.</summary>
        public IEnumerator Run()
        {
            if (_root == null) Build();
            _black.color = Color.black;
            _devil = Picture("Devil", Frame(0), new Vector2(_devilSize, _devilSize), _devilBase);
            _devilRect = _devil.rectTransform;
            _devil.rectTransform.sizeDelta = new Vector2(_devilSize, _devilSize);
            _devil.color = new Color(1f, 1f, 1f, 0f);
            for (int i = 0; i < 3; i++)
            {
                _vessels[i] = Picture("Vessel" + i, _config.VesselSprite, new Vector2(250, 333), new Vector2((i - 1) * 360, -40));
                _vessels[i].color = new Color(1f, 1f, 1f, 0f);
            }
            BuildBox();
            _host.StartCoroutine(Float());

            yield return Wait(1.2f);
            // Дьявол проступает из темноты.
            for (float t = 0f; t < 1f && !_skipAll; t += Time.unscaledDeltaTime / 3f)
            {
                _devil.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, t));
                if (SkipPressed()) _skipAll = true;
                yield return null;
            }
            _devil.color = Color.white;

            if (!_skipAll) yield return RiseBox(true);

            for (int i = 0; i < Lines.Length && !_skipAll; i++)
            {
                yield return Present(i);
                yield return Speak(Lines[i]);
                yield return WaitForNext();
            }

            // Конец: всё уходит в темноту.
            yield return RiseBox(false);
            _floatAmount = 0f;
            yield return FadeStage(1f, 0f, 0.6f);
        }

        private void BuildBox()
        {
            _box = UiFactory.Panel("DialogueBox", _stage, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, -340), new Vector2(1560, 280), _config.DialogueBoxColor).rectTransform;
            var name = UiFactory.Text("Speaker", _box, new Vector2(0f, 1f), new Vector2(210, -36), new Vector2(260, 44), 34, TextAlignmentOptions.Left);
            name.text = "DEVIL";
            name.fontStyle = FontStyles.Bold;
            name.color = new Color(1f, 0.35f, 0.3f);
            _text = UiFactory.FillText("Line", _box, 42, TextAlignmentOptions.TopLeft, 0f);
            var rect = _text.rectTransform;
            rect.offsetMin = new Vector2(60, 40);
            rect.offsetMax = new Vector2(-60, -66);
            _text.color = _config.DialogueTextColor;
            _text.outlineWidth = 0f;
            _text.enableAutoSizing = true; // длинные реплики ужимаются, чтобы влезть в окно
            _text.fontSizeMin = 24;
            _text.fontSizeMax = 42;
            _text.text = "";
            _hint = UiFactory.Text("Hint", _box, new Vector2(1f, 0f), new Vector2(-50, 34), new Vector2(520, 36), 26, TextAlignmentOptions.Right, new Vector2(1f, 0.5f));
            _hint.text = "Space - next  |  Esc - skip";
            _hint.color = new Color(1f, 1f, 1f, 0.5f);
        }

        private IEnumerator RiseBox(bool up)
        {
            float from = _box.anchoredPosition.y, to = up ? 50f : -340f;
            if (up) _hint.gameObject.SetActive(true);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.7f)
            {
                _box.anchoredPosition = new Vector2(0, Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }
            _box.anchoredPosition = new Vector2(0, to);
        }

        /// <summary>Что на экране для строки: голова одна, голова + сосуды, сосуд с трещиной, веер карт.</summary>
        private IEnumerator Present(int line)
        {
            if (line == VesselsFrom)
            {
                _host.StartCoroutine(MoveDevil(new Vector2(0, 330), 380f, 0.9f));
                yield return FadeVessels(0f, 1f, 1.1f);
            }
            else if (line == BrokenAt)
            {
                yield return Shake(_vessels[2].rectTransform, 0.5f);
                _vessels[2].sprite = _config.VesselBrokenSprite;
            }
            if (line == FanAt)
            {
                _host.StartCoroutine(FadeVessels(1f, 0f, 0.6f));
                yield return FadeImage(_devil, 0f, 0.7f);
                _host.StartCoroutine(Fan());
            }
        }

        // ---------- Печать, рот, голос ----------

        private IEnumerator Speak(string line)
        {
            _text.text = line;
            _text.maxVisibleCharacters = 0;
            _hint.enabled = false;
            _speaking = true;
            if (_config.DevilVoice != null && !_skipAll)
            {
                _audio.Stop();
                _audio.PlayOneShot(_config.DevilVoice, Mathf.Clamp01(_config.DevilVoiceVolume));
            }
            _host.StartCoroutine(Mouth());

            float shown = 0f;
            int total = line.Length;
            while (shown < total)
            {
                if (SkipPressed()) { _skipAll = true; break; }
                if (NextPressed()) break;
                shown += Time.unscaledDeltaTime * 38f;
                _text.maxVisibleCharacters = Mathf.Min(total, (int)shown);
                yield return null;
            }
            _text.maxVisibleCharacters = total;
            _speaking = false;
            _hint.enabled = true;
        }

        private IEnumerator WaitForNext()
        {
            if (_skipAll) yield break;
            yield return null; // нажатие, дописавшее строку, не считается переходом
            while (!NextPressed())
            {
                if (SkipPressed()) { _skipAll = true; yield break; }
                _hint.color = new Color(1f, 1f, 1f, 0.35f + 0.35f * Mathf.PingPong(Time.unscaledTime * 1.5f, 1f));
                yield return null;
            }
        }

        private IEnumerator Mouth()
        {
            int step = 0;
            var order = new[] { 0, 1, 2, 1 };
            while (_speaking && _devil != null)
            {
                _devil.sprite = Frame(order[step++ % order.Length]);
                yield return new WaitForSecondsRealtime(0.11f);
            }
            if (_devil != null) _devil.sprite = Frame(0);
        }

        private Sprite Frame(int index) =>
            _config.DevilFrames != null && _config.DevilFrames.Length > 0 ? _config.DevilFrames[Mathf.Clamp(index, 0, _config.DevilFrames.Length - 1)] : null;

        private IEnumerator Float()
        {
            while (_root != null && _devil != null)
            {
                float t = Time.unscaledTime;
                _devilRect.anchoredPosition = _devilBase + new Vector2(Mathf.Sin(t * 0.8f) * 18f, Mathf.Sin(t * 1.3f) * 22f) * _floatAmount;
                _devilRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 2.5f * _floatAmount);
                yield return null;
            }
        }

        private IEnumerator MoveDevil(Vector2 to, float size, float seconds)
        {
            var from = _devilBase;
            float fromSize = _devilRect.sizeDelta.x;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                _devilBase = Vector2.Lerp(from, to, k);
                float s = Mathf.Lerp(fromSize, size, k);
                _devilRect.sizeDelta = new Vector2(s, s);
                yield return null;
            }
            _devilBase = to;
        }

        // ---------- Веер карт ----------

        private IEnumerator Fan()
        {
            var cards = new List<CardData>();
            foreach (var card in _catalog.All) if (card.Kind == CardKind.Unit) cards.Add(card);
            foreach (var card in _catalog.All) if (card.Kind != CardKind.Unit && cards.Count < 9) cards.Add(card);
            int n = cards.Count;
            const float radius = 900f, spread = 62f, scale = 1.9f;
            var holder = UiFactory.Rect("Fan", _stage, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 235), Vector2.zero);
            for (int i = 0; i < n; i++)
            {
                float a = n == 1 ? 0f : Mathf.Lerp(-spread / 2f, spread / 2f, i / (float)(n - 1));
                var face = CardFace.Build(holder, "Fan " + cards[i].Id, cards[i], _config, PlayerId.Left);
                var group = face.Root.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.blocksRaycasts = false;
                _host.StartCoroutine(FanCard(face.Root, group, a, radius, scale, i * 0.16f));
            }
            yield return null;
        }

        private IEnumerator FanCard(RectTransform card, CanvasGroup group, float angle, float radius, float scale, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            float rad = angle * Mathf.Deg2Rad;
            var target = new Vector2(Mathf.Sin(rad) * radius, Mathf.Cos(rad) * radius - radius);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.9f)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                card.anchoredPosition = Vector2.Lerp(new Vector2(0, -radius * 0.08f), target, k);
                card.localRotation = Quaternion.Euler(0f, 0f, -angle * k);
                card.localScale = Vector3.one * Mathf.Lerp(scale * 0.6f, scale, k);
                group.alpha = k;
                yield return null;
            }
            card.anchoredPosition = target;
            card.localRotation = Quaternion.Euler(0f, 0f, -angle);
            card.localScale = Vector3.one * scale;
            group.alpha = 1f;
        }

        // ---------- Мелочи ----------

        private static bool NextPressed()
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            return (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                   || (m != null && m.leftButton.wasPressedThisFrame);
        }

        private static bool SkipPressed() => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        private IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !_skipAll; t += Time.unscaledDeltaTime)
            {
                if (SkipPressed()) _skipAll = true;
                yield return null;
            }
        }

        private IEnumerator FadeVessels(float from, float to, float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                foreach (var v in _vessels) v.color = new Color(1f, 1f, 1f, Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }
            foreach (var v in _vessels) v.color = new Color(1f, 1f, 1f, to);
        }

        private IEnumerator FadeImage(Image image, float to, float seconds)
        {
            float from = image.color.a;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                image.color = new Color(1f, 1f, 1f, Mathf.Lerp(from, to, t));
                yield return null;
            }
            image.color = new Color(1f, 1f, 1f, to);
        }

        private IEnumerator Shake(RectTransform rect, float seconds)
        {
            var home = rect.anchoredPosition;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                rect.anchoredPosition = home + Random.insideUnitCircle * 10f * (1f - t / seconds);
                yield return null;
            }
            rect.anchoredPosition = home;
        }

        /// <summary>Всё содержимое сцены (кроме чёрного фона) гаснет; чёрный фон остаётся.</summary>
        private IEnumerator FadeStage(float from, float to, float seconds)
        {
            var group = _stage.GetComponent<CanvasGroup>();
            if (group == null) group = _stage.gameObject.AddComponent<CanvasGroup>();
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                group.alpha = Mathf.Lerp(from, to, t);
                yield return null;
            }
            group.alpha = to;
        }

        /// <summary>Чёрный фон растворяется — под ним уже видна сцена аукциона.</summary>
        public IEnumerator FadeOut(float seconds)
        {
            if (_root == null) yield break;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                _black.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            Object.Destroy(_root);
            _root = null;
        }
    }
}
