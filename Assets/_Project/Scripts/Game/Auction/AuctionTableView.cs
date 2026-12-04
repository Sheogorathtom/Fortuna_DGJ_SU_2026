using System.Collections;
using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Core.Cards;
using Fortuna.Game.Config;
using Fortuna.Game.Util;
using TMPro;
using UnityEngine;

namespace Fortuna.Game.Auction
{
    /// <summary>
    /// 3D-стол аукциона по референсу: слева карты и монеты игрока, справа бота, в центре лот и колода
    /// рубашкой вверх со счётчиком. Свечи и декор. Только показывает: анимации запускают презентеры событий.
    /// </summary>
    public sealed class AuctionTableView : MonoBehaviour
    {
        // Раскладка в координатах стола (X — вправо, Z — к верху экрана).
        public static readonly Vector2 TableSize = new Vector2(18f, 10.5f);
        private static readonly Vector3 LotPosition = new Vector3(-0.95f, 0f, 0.75f);
        private static readonly Vector3 DeckPosition = new Vector3(1.55f, 0f, 0.75f);
        private const float LotScale = 2.1f;
        private const float DeckScale = 1.3f;
        private const float WonScale = 1.05f;
        private const float AreaCenterX = 5.35f;
        private const int CardsPerRow = 4;
        private const int CoinsPerStack = 5;

        private sealed class SideArea
        {
            public readonly List<TableCard> Cards = new List<TableCard>();
            public readonly List<Transform> Coins = new List<Transform>();
            public TextMeshPro Label;
            public Vector3 CoinCenter;
        }

        private readonly List<TableCard> _deck = new List<TableCard>();
        private readonly Dictionary<PlayerId, SideArea> _sides = new Dictionary<PlayerId, SideArea>();
        private VisualConfig _config;
        private CardCatalog _catalog;
        private TextMeshPro _deckCounter;
        private TableCard _lot;

        public Vector3 LotWorldPosition => transform.TransformPoint(LotPosition);

        public static AuctionTableView Create(VisualConfig config, CardCatalog catalog)
        {
            var view = new GameObject("AuctionTable").AddComponent<AuctionTableView>();
            view._config = config;
            view._catalog = catalog;
            view.Build();
            return view;
        }

        private void Build()
        {
            var table = MaterialFactory.Primitive(PrimitiveType.Cube, "Table", transform, MaterialFactory.Lit(_config.TableColor));
            table.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            table.transform.localScale = new Vector3(TableSize.x, 0.3f, TableSize.y);

            var floor = MaterialFactory.Primitive(PrimitiveType.Cube, "Floor", transform, MaterialFactory.Lit(_config.TableColor * 0.35f));
            floor.transform.localPosition = new Vector3(0f, -0.9f, 0f);
            floor.transform.localScale = new Vector3(60f, 0.2f, 40f);

            foreach (var side in new[] { PlayerId.Left, PlayerId.Right })
            {
                float x = SideX(side, AreaCenterX);
                Felt($"Area {side}", new Vector3(x, 0f, 0.55f), new Vector2(5.2f, 5.7f));
                var area = new SideArea
                {
                    Label = Label($"Label {side}", new Vector3(x, 0.01f, 3.0f), new Vector2(5f, 0.5f), 3.2f),
                    CoinCenter = new Vector3(x, 0f, -1.55f),
                };
                _sides[side] = area;
                UpdateLabel(side);
            }

            Felt("Center", new Vector3(0.3f, 0f, 0.55f), new Vector2(4.9f, 5.7f));
            _deckCounter = Label("DeckCounter", DeckPosition + new Vector3(0f, 0.01f, -1.3f), new Vector2(2.4f, 0.5f), 3.2f);
            _deckCounter.text = "";

            BuildCandles();
            BuildDecor();
        }

        public void UpdateLabel(PlayerId side)
        {
            var area = _sides[side];
            string who = side == PlayerId.Left ? "игрока" : "бота";
            area.Label.text = $"Карты {who} ({area.Cards.Count})";
        }

        // ---------- Монеты ----------

        public void SetCoins(PlayerId side, int coins)
        {
            var area = _sides[side];
            while (area.Coins.Count > coins)
            {
                var last = area.Coins[area.Coins.Count - 1];
                area.Coins.RemoveAt(area.Coins.Count - 1);
                Destroy(last.gameObject);
            }
            while (area.Coins.Count < coins)
            {
                var coin = CreateCoin(side);
                coin.position = CoinSlot(area, area.Coins.Count);
                area.Coins.Add(coin);
            }
        }

        /// <summary>Оплата: монеты улетают со стопки на лот и исчезают (остаток сгорает так же).</summary>
        public IEnumerator PayCoins(PlayerId side, int amount, Vector3 target)
        {
            var area = _sides[side];
            var flying = new List<Transform>();
            for (int i = 0; i < amount && area.Coins.Count > 0; i++)
            {
                var coin = area.Coins[area.Coins.Count - 1];
                area.Coins.RemoveAt(area.Coins.Count - 1);
                flying.Add(coin);
            }
            if (flying.Count == 0) yield break;

            float stagger = Mathf.Min(0.06f, 0.6f / flying.Count);
            for (int i = 0; i < flying.Count; i++)
            {
                StartCoroutine(FlyAndVanish(flying[i], target + new Vector3(Random.Range(-0.3f, 0.3f), 0.1f, Random.Range(-0.3f, 0.3f))));
                yield return new WaitForSeconds(stagger);
            }
            yield return new WaitForSeconds(_config.CoinFlySeconds);
        }

        public Vector3 CoinCenter(PlayerId side) => transform.TransformPoint(_sides[side].CoinCenter);

        private IEnumerator FlyAndVanish(Transform coin, Vector3 target)
        {
            var start = coin.position;
            var startScale = coin.localScale;
            for (float t = 0f; t < 1f; t += Time.deltaTime / _config.CoinFlySeconds)
            {
                coin.position = Vector3.Lerp(start, target, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.8f;
                coin.localScale = startScale * (t < 0.7f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.7f) / 0.3f));
                yield return null;
            }
            Destroy(coin.gameObject);
        }

        private Transform CreateCoin(PlayerId side)
        {
            Transform coin;
            if (_config.CoinModel != null)
            {
                coin = Instantiate(_config.CoinModel, transform).transform;
                coin.localScale = Vector3.one * _config.CoinScale;
            }
            else
            {
                coin = MaterialFactory.Primitive(PrimitiveType.Cylinder, "Coin", transform, MaterialFactory.Lit(new Color(0.95f, 0.72f, 0.22f))).transform;
                coin.localScale = new Vector3(0.34f, 0.022f, 0.34f);
            }
            coin.name = $"Coin {side}";
            coin.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            return coin;
        }

        private Vector3 CoinSlot(SideArea area, int index)
        {
            int stack = index / CoinsPerStack;
            int level = index % CoinsPerStack;
            int row = stack / 4;
            int col = stack % 4;
            var offset = new Vector3((col - 1.5f) * 0.46f + (row % 2) * 0.23f, 0.03f + level * 0.045f, -row * 0.42f + 0.2f);
            return transform.TransformPoint(area.CoinCenter + offset);
        }

        // ---------- Колода и лоты ----------

        /// <summary>Тасовка на глазах у игрока: карты раскладываются, делятся на две стопки и перемешиваются.</summary>
        public IEnumerator Shuffle(int deckSize)
        {
            foreach (var card in _deck) Destroy(card.gameObject);
            _deck.Clear();
            for (int i = 0; i < deckSize; i++)
            {
                var card = TableCard.CreateFaceDown(transform, _config);
                card.transform.position = DeckSlot(i);
                card.transform.localScale = Vector3.one * DeckScale;
                _deck.Add(card);
            }
            SetDeckCount(deckSize);

            float half = _config.ShuffleSeconds * 0.5f;
            // 1) разложить веером в две стопки
            yield return MoveAll(i => DeckPosition + new Vector3(i % 2 == 0 ? -1.15f : 1.15f, 0.025f * (i / 2) * DeckScale, Random.Range(-0.05f, 0.05f)), half * 0.6f, 0.35f);
            // 2) перемешать: карты в случайном порядке возвращаются в одну стопку
            Shuffle(_deck);
            yield return MoveAll(i => DeckPosition + Vector3.up * (0.025f * i * DeckScale), half * 0.7f, 0.5f, stagger: half * 0.7f / Mathf.Max(1, deckSize));
            for (int i = 0; i < _deck.Count; i++) _deck[i].transform.position = DeckSlot(i);
        }

        public IEnumerator OpenLot(string cardId, int deckRemaining)
        {
            if (_deck.Count == 0) yield break;
            var card = _deck[_deck.Count - 1];
            _deck.RemoveAt(_deck.Count - 1);
            SetDeckCount(deckRemaining);
            if (_catalog.TryGet(cardId, out var data)) card.Reveal(data, _config);
            _lot = card;
            yield return card.MoveTo(transform.TransformPoint(LotPosition), LotScale, _config.CardMoveSeconds * 1.3f, faceUp: true, arc: 1.2f);
        }

        public IEnumerator AwardLot(PlayerId winner)
        {
            if (_lot == null) yield break;
            var area = _sides[winner];
            var card = _lot;
            _lot = null;
            int index = area.Cards.Count;
            area.Cards.Add(card);
            yield return card.MoveTo(WonSlot(winner, index), WonScale, _config.CardMoveSeconds);
            UpdateLabel(winner);
        }

        private void SetDeckCount(int count) => _deckCounter.text = $"Колода: {count}";

        private Vector3 DeckSlot(int index) => transform.TransformPoint(DeckPosition + Vector3.up * (0.025f * index * DeckScale));

        private Vector3 WonSlot(PlayerId side, int index)
        {
            int row = index / CardsPerRow;
            int col = index % CardsPerRow;
            float step = TableCard.Size.x * WonScale + 0.15f;
            float x = SideX(side, AreaCenterX) + (col - (CardsPerRow - 1) * 0.5f) * step;
            float z = 1.6f - row * (TableCard.Size.y * WonScale + 0.1f);
            return transform.TransformPoint(new Vector3(x, 0.02f, z));
        }

        private IEnumerator MoveAll(System.Func<int, Vector3> target, float seconds, float arc, float stagger = 0f)
        {
            var running = new List<Coroutine>();
            for (int i = 0; i < _deck.Count; i++)
            {
                running.Add(StartCoroutine(_deck[i].MoveTo(transform.TransformPoint(target(i)), DeckScale, seconds, arc: arc)));
                if (stagger > 0f) yield return new WaitForSeconds(stagger);
            }
            foreach (var routine in running) yield return routine;
        }

        private static void Shuffle(List<TableCard> cards)
        {
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1); // только визуальная перетасовка: порядок лотов задаёт ядро
                (cards[i], cards[j]) = (cards[j], cards[i]);
            }
        }

        // ---------- Окружение ----------

        private void BuildCandles()
        {
            var positions = _config.CandlePositions.Count > 0
                ? _config.CandlePositions
                : new List<Vector3>
                {
                    new Vector3(-8.45f, 0f, 2.6f), new Vector3(-8.2f, 0f, 3.3f), new Vector3(-8.6f, 0f, 3.8f),
                    new Vector3(8.4f, 0f, 3.2f), new Vector3(8.6f, 0f, 2.5f), new Vector3(8.4f, 0f, -3.6f),
                };
            for (int i = 0; i < positions.Count; i++)
                Candle(positions[i], 0.45f + (i * 37 % 5) * 0.09f, i);
        }

        private void Candle(Vector3 position, float height, int index)
        {
            var root = new GameObject($"Candle {index}").transform;
            root.SetParent(transform, false);
            root.localPosition = position;

            var wax = MaterialFactory.Primitive(PrimitiveType.Cylinder, "Wax", root, MaterialFactory.Lit(_config.CandleColor));
            wax.transform.localScale = new Vector3(0.24f, height * 0.5f, 0.24f);
            wax.transform.localPosition = Vector3.up * height * 0.5f;

            var flame = MaterialFactory.Primitive(PrimitiveType.Sphere, "Flame", root, MaterialFactory.Transparent(new Color(1f, 0.8f, 0.35f, 0.95f)));
            flame.transform.localScale = new Vector3(0.09f, 0.17f, 0.09f);
            flame.transform.localPosition = Vector3.up * (height + 0.1f);

            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = Vector3.up * (height + 0.35f);
            light.type = LightType.Point;
            light.color = _config.CandleLightColor;
            light.range = 7f;
            light.intensity = 2.2f;
            light.shadows = LightShadows.None;
            root.gameObject.AddComponent<CandleFlicker>().Init(light, flame.transform, index);
        }

        private void BuildDecor()
        {
            foreach (var item in _config.AuctionDecor)
            {
                if (item?.Model == null) continue;
                var decor = Instantiate(item.Model, transform);
                decor.transform.localPosition = item.Position;
                decor.transform.localRotation = Quaternion.Euler(0f, item.RotationY, 0f);
                decor.transform.localScale = Vector3.one * item.Scale;
            }
        }

        private void Felt(string name, Vector3 center, Vector2 size)
        {
            var trim = MaterialFactory.Primitive(PrimitiveType.Cube, name + " Trim", transform, MaterialFactory.Lit(_config.CardBackOrnamentColor * 0.45f));
            trim.transform.localPosition = center + Vector3.up * 0.002f;
            trim.transform.localScale = new Vector3(size.x, 0.004f, size.y);
            var felt = MaterialFactory.Primitive(PrimitiveType.Cube, name, transform, MaterialFactory.Lit(_config.TableFeltColor));
            felt.transform.localPosition = center + Vector3.up * 0.004f;
            felt.transform.localScale = new Vector3(size.x - 0.12f, 0.004f, size.y - 0.12f);
        }

        private TextMeshPro Label(string name, Vector3 position, Vector2 size, float fontSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var text = go.AddComponent<TextMeshPro>();
            text.rectTransform.sizeDelta = size;
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = _config.PaperColor;
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(0, 0, 0, 220);
            return text;
        }

        private static float SideX(PlayerId side, float x) => side == PlayerId.Left ? -x : x;
    }

    /// <summary>Живое пламя: свет и язычок слегка дрожат.</summary>
    public sealed class CandleFlicker : MonoBehaviour
    {
        private Light _light;
        private Transform _flame;
        private float _baseIntensity;
        private Vector3 _baseScale;
        private float _seed;

        public void Init(Light light, Transform flame, int seed)
        {
            _light = light;
            _flame = flame;
            _baseIntensity = light.intensity;
            _baseScale = flame.localScale;
            _seed = seed * 7.13f;
        }

        private void Update()
        {
            float n = Mathf.PerlinNoise(_seed, Time.time * 3.2f);
            _light.intensity = _baseIntensity * (0.8f + 0.4f * n);
            _flame.localScale = new Vector3(_baseScale.x, _baseScale.y * (0.85f + 0.3f * n), _baseScale.z);
        }
    }
}
