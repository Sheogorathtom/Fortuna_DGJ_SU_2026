using System;
using System.Collections;
using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Game.Config;
using Fortuna.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fortuna.Game.Auction
{
    /// <summary>
    /// Экранный слой аукциона по референсу (GDD §5): сверху название фазы, подсказка и плашки участников,
    /// снизу чей ход, текущая и своя ставка, +1/+2/+5, «Пас», «Поставить» и номер раунда.
    /// Ничего не решает: значения задают презентеры и контроллер ввода.
    /// </summary>
    public sealed class AuctionHud : MonoBehaviour
    {
        private sealed class Plate
        {
            public TextMeshProUGUI Title;
            public TextMeshProUGUI Coins;
            public TextMeshProUGUI Cards;
        }

        private readonly Dictionary<PlayerId, Plate> _plates = new Dictionary<PlayerId, Plate>();
        private VisualConfig _config;
        private int _cardsPerPlayer;
        private TextMeshProUGUI _hint;
        private TextMeshProUGUI _turn;
        private TextMeshProUGUI _status;
        private TextMeshProUGUI _currentBid;
        private TextMeshProUGUI _myBid;
        private TextMeshProUGUI _round;
        private RectTransform _summary;
        private TextMeshProUGUI _summaryTitle;
        private TextMeshProUGUI _summaryText;
        private TextMeshProUGUI _summaryRight;
        private TextMeshProUGUI _summaryFooter;
        private RectTransform _notice;
        private TextMeshProUGUI _noticeTitle;
        private TextMeshProUGUI _noticeText;
        private Coroutine _statusFade;

        public Button Plus1 { get; private set; }
        public Button Plus2 { get; private set; }
        public Button Plus5 { get; private set; }
        public Button ResetButton { get; private set; }
        public Button PassButton { get; private set; }
        public Button PlaceButton { get; private set; }
        public Button SummaryButton { get; private set; }
        public Button NoticeButton { get; private set; }

        /// <summary>Открыто окно-объяснение: ставки ждут, пока игрок его не закроет.</summary>
        public bool NoticeShown => _notice != null && _notice.gameObject.activeSelf;
        private TextMeshProUGUI _placeLabel;

        public static AuctionHud Create(VisualConfig config, int cardsPerPlayer)
        {
            var root = new GameObject("AuctionHud");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            var hud = root.AddComponent<AuctionHud>();
            hud._config = config;
            hud._cardsPerPlayer = cardsPerPlayer;
            hud.Build();
            return hud;
        }

        private void Build()
        {
            var top = new Vector2(0.5f, 1f);
            var titlePanel = Paper("Title", top, new Vector2(0, -18), new Vector2(460, 74));
            var title = Ink(titlePanel.transform, "Auction", 52, true);
            title.characterSpacing = 4;
            var hintPanel = Paper("Hint", top, new Vector2(0, -98), new Vector2(980, 48), 0.85f);
            _hint = Ink(hintPanel.transform, "", 26, false);

            _plates[PlayerId.Left] = CreatePlate(PlayerId.Left, new Vector2(0, 1), new Vector2(28, -18));
            _plates[PlayerId.Right] = CreatePlate(PlayerId.Right, new Vector2(1, 1), new Vector2(-28, -18));

            var bottom = new Vector2(0.5f, 0f);
            var turnPanel = Paper("Turn", bottom, new Vector2(0, 252), new Vector2(380, 66));
            _turn = Ink(turnPanel.transform, "", 40, true);

            _status = UiFactory.Text("Status", transform, bottom, new Vector2(0, 340), new Vector2(1400, 50), 30, TextAlignmentOptions.Center);
            _status.color = _config.PaperColor;
            _status.alpha = 0f;

            var bar = UiFactory.Panel("BidBar", transform, bottom, new Vector2(0.5f, 0f), new Vector2(0, 62), new Vector2(1600, 176), _config.TableColor * 0.8f + Color.black * 0.2f);
            ((Image)bar).color = WithAlpha(_config.TableFeltColor, 0.92f);

            var bids = UiFactory.Panel("Bids", bar.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(28, 0), new Vector2(430, 136), _config.PaperColor);
            _currentBid = InkAt(bids.transform, "CurrentBid", new Vector2(0, 30), new Vector2(400, 50), 32);
            _myBid = InkAt(bids.transform, "MyBid", new Vector2(0, -30), new Vector2(400, 50), 32);

            float x = 486f;
            Plus1 = BarButton(bar.transform, "+1", ref x, 120, _config.PaperColor);
            Plus2 = BarButton(bar.transform, "+2", ref x, 120, _config.PaperColor);
            Plus5 = BarButton(bar.transform, "+5", ref x, 120, _config.PaperColor);
            ResetButton = BarButton(bar.transform, "Reset", ref x, 120, _config.PaperColor * 0.8f, 28);
            PassButton = BarButton(bar.transform, "Pass", ref x, 150, new Color(0.62f, 0.27f, 0.22f), textColor: _config.PaperColor);
            PlaceButton = BarButton(bar.transform, "› Place ‹", ref x, 360, new Color(0.95f, 0.62f, 0.2f), 42);
            _placeLabel = PlaceButton.GetComponentInChildren<TextMeshProUGUI>();

            var roundPanel = Paper("Round", bottom, new Vector2(0, 10), new Vector2(760, 44), 0.85f);
            _round = Ink(roundPanel.transform, "", 26, false);

            BuildSummary();
            BuildNotice();
        }

        // ---------- Значения ----------

        public void SetRound(int round, int attempt, int leftWins, int rightWins) =>
            _round.text = (attempt > 1 ? $"Round {round} (replay {attempt - 1})" : $"Round {round}")
                          + $"  ·  Score {leftWins} : {rightWins}  ·  Auction phase";

        public void SetCoins(PlayerId side, int coins) => _plates[side].Coins.text = $"Coins   <color=#8b1a10><b>{coins}</b></color>";

        public void SetCards(PlayerId side, int cards) => _plates[side].Cards.text = $"Cards   <b>{cards}/{_cardsPerPlayer}</b>";

        public void SetActive(PlayerId? side)
        {
            foreach (var pair in _plates)
            {
                string name = _config.SideName(pair.Key).ToUpperInvariant();
                pair.Value.Title.text = pair.Key == side ? $"» {name}" : name;
            }
            _turn.text = side == null ? "Auction" : side == PlayerId.Left ? "Your turn" : "Devil's turn";
        }

        public void SetHint(string text) => _hint.text = text;

        public void SetBids(int currentBid, int myBid, bool freeChoice)
        {
            _currentBid.text = $"Current bid:  <color=#8b1a10><b>{currentBid}</b></color>";
            _myBid.text = freeChoice ? "Free card" : $"Your bid:  <color=#8b1a10><b>{myBid}</b></color>";
            _placeLabel.text = freeChoice ? "› Take ‹" : "› Place ‹";
        }

        public void SetButtons(bool plus1, bool plus2, bool plus5, bool reset, bool pass, bool place)
        {
            Plus1.interactable = plus1;
            Plus2.interactable = plus2;
            Plus5.interactable = plus5;
            ResetButton.interactable = reset;
            PassButton.interactable = pass;
            PlaceButton.interactable = place;
        }

        /// <summary>Строка-событие над панелью ставок («Бот: ставка 3»), гаснет сама.</summary>
        public void ShowStatus(string text, Color? color = null)
        {
            _status.text = text;
            _status.color = color ?? _config.PaperColor;
            if (_statusFade != null) StopCoroutine(_statusFade);
            _statusFade = StartCoroutine(FadeStatus());
        }

        /// <summary>Итог аукциона: два столбца карт (слева — игрок, справа — бот), подпись и кнопка.</summary>
        public void ShowSummary(string title, string leftColumn, string rightColumn, string footer, string button)
        {
            _summaryTitle.text = title;
            _summaryText.text = leftColumn;
            _summaryRight.text = rightColumn;
            _summaryFooter.text = footer;
            SummaryButton.GetComponentInChildren<TextMeshProUGUI>().text = button;
            _summary.gameObject.SetActive(true);
        }

        /// <summary>Окно с объяснением, почему ставка не отправлена. Закрывается кнопкой «Понятно» (или Enter / Esc).</summary>
        public void ShowNotice(string title, string text)
        {
            _noticeTitle.text = title;
            _noticeText.text = text;
            _notice.SetAsLastSibling();
            _notice.gameObject.SetActive(true);
        }

        public void HideNotice() => _notice.gameObject.SetActive(false);

        private IEnumerator FadeStatus()
        {
            _status.alpha = 1f;
            yield return new WaitForSeconds(2.2f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                _status.alpha = 1f - t;
                yield return null;
            }
            _status.alpha = 0f;
        }

        // ---------- Построение ----------

        private Plate CreatePlate(PlayerId side, Vector2 anchor, Vector2 position)
        {
            var panel = UiFactory.Panel($"Plate {side}", transform, anchor, anchor, position, new Vector2(330, 190), _config.PaperColor);
            var color = _config.SideColor(side);
            var stripe = UiFactory.Divider("Stripe", panel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(330, 16), color);
            stripe.raycastTarget = false;
            var plate = new Plate
            {
                Title = InkAt(panel.transform, "Title", new Vector2(0, 52), new Vector2(300, 64), 46, true),
                Coins = InkAt(panel.transform, "Coins", new Vector2(0, -6), new Vector2(300, 48), 32),
                Cards = InkAt(panel.transform, "Cards", new Vector2(0, -56), new Vector2(300, 48), 32),
            };
            plate.Title.color = Color.Lerp(_config.PaperInkColor, color, 0.75f); // You — синий, Devil — красный
            return plate;
        }

        private void BuildSummary()
        {
            _summary = UiFactory.Rect("Summary", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080));
            var dim = _summary.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.6f);
            var panel = UiFactory.Panel("Panel", _summary, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1080, 600), _config.PaperColor);
            _summaryTitle = InkAt(panel.transform, "Title", new Vector2(0, 250), new Vector2(900, 70), 48, true);
            _summaryFooter = InkAt(panel.transform, "Footer", new Vector2(0, 200), new Vector2(1000, 30), 20);
            _summaryText = InkAt(panel.transform, "Left", new Vector2(-265, -10), new Vector2(480, 320), 22);
            _summaryText.alignment = TextAlignmentOptions.TopLeft;
            _summaryRight = InkAt(panel.transform, "Right", new Vector2(265, -10), new Vector2(480, 320), 22);
            _summaryRight.alignment = TextAlignmentOptions.TopLeft;
            SummaryButton = UiFactory.Button("Continue", panel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(380, 80),
                new Color(0.95f, 0.62f, 0.2f), "", 36);
            InkLabel(SummaryButton);
            _summary.gameObject.SetActive(false);
        }

        private void BuildNotice()
        {
            _notice = UiFactory.Rect("Notice", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080));
            var dim = _notice.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.45f);
            var panel = UiFactory.Panel("Panel", _notice, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(940, 380), _config.PaperColor);
            _noticeTitle = InkAt(panel.transform, "Title", new Vector2(0, 130), new Vector2(880, 70), 44, true);
            _noticeText = InkAt(panel.transform, "Text", new Vector2(0, 20), new Vector2(880, 150), 30);
            NoticeButton = UiFactory.Button("Ok", panel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 28), new Vector2(300, 76),
                new Color(0.95f, 0.62f, 0.2f), "OK", 34);
            InkLabel(NoticeButton);
            NoticeButton.onClick.AddListener(HideNotice);
            _notice.gameObject.SetActive(false);
        }

        private Button BarButton(Transform bar, string label, ref float x, float width, Color color, float fontSize = 46, Color? textColor = null)
        {
            var button = UiFactory.Button(label, bar, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(width, 120), color, label, fontSize);
            InkLabel(button, textColor);
            x += width + 18f;
            return button;
        }

        private void InkLabel(Button button, Color? color = null)
        {
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.color = color ?? _config.PaperInkColor;
            text.outlineWidth = 0f;
        }

        private Image Paper(string name, Vector2 anchor, Vector2 position, Vector2 size, float alpha = 1f)
        {
            var pivot = new Vector2(0.5f, anchor.y);
            var panel = UiFactory.Panel(name, transform, anchor, pivot, position, size, WithAlpha(_config.PaperColor, alpha));
            panel.raycastTarget = false;
            return panel;
        }

        private TextMeshProUGUI Ink(Transform parent, string value, float fontSize, bool bold)
        {
            var text = UiFactory.FillText("Text", parent, fontSize, TextAlignmentOptions.Center, 4f);
            Style(text, bold);
            text.text = value;
            return text;
        }

        private TextMeshProUGUI InkAt(Transform parent, string name, Vector2 position, Vector2 size, float fontSize, bool bold = false)
        {
            var text = UiFactory.Text(name, parent, new Vector2(0.5f, 0.5f), position, size, fontSize, TextAlignmentOptions.Center);
            Style(text, bold);
            return text;
        }

        private void Style(TextMeshProUGUI text, bool bold)
        {
            text.color = _config.PaperInkColor;
            text.outlineWidth = 0f;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.enableAutoSizing = true;
            text.fontSizeMin = 14;
            text.fontSizeMax = text.fontSize;
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
