using System.Collections;
using System.Linq;
using Fortuna.Core;
using Fortuna.Core.Cards;
using Fortuna.Core.Effects;
using Fortuna.Game.Config;
using Fortuna.Game.UI;
using Fortuna.Game.Units;
using Fortuna.Game.Util;
using TMPro;
using UnityEngine;

namespace Fortuna.Game.Auction
{
    /// <summary>
    /// Карта на столе аукциона: «старая бумага» с ценой, названием, описанием и статами, рубашка снизу.
    /// Юнит показан моделью игрока прямо на карте (GDD §5), способность — схемой своей области.
    /// Лицо/рубашка определяются поворотом: переворот — вращение вокруг продольной оси.
    /// </summary>
    public sealed class TableCard : MonoBehaviour
    {
        public static readonly Vector2 Size = new Vector2(1f, 1.4f);
        private const float Thickness = 0.02f;

        private Transform _model;
        private bool _faceUp;
        private float _faceDownRoll = 180f; // из VisualConfig.CardFaceDownRoll
        private float _faceUpYaw = 180f;    // из VisualConfig.CardFaceUpYaw
        private float _faceDownYaw = 0f;    // из VisualConfig.CardFaceDownYaw

        public string CardId { get; private set; }

        /// <summary>Рубашкой вверх; лицо заполняется позже (Reveal), чтобы колода не выдавала порядок карт.</summary>
        public static TableCard CreateFaceDown(Transform parent, VisualConfig config)
        {
            var root = new GameObject("Card (hidden)");
            root.transform.SetParent(parent, false);
            var card = root.AddComponent<TableCard>();
            card._faceDownRoll = config.CardFaceDownRoll;
            card._faceUpYaw = config.CardFaceUpYaw;
            card._faceDownYaw = config.CardFaceDownYaw;

            var body = MaterialFactory.Primitive(PrimitiveType.Cube, "Body", root.transform, MaterialFactory.Matte(config.PaperColor));
            body.transform.localScale = new Vector3(Size.x, Thickness, Size.y);

            var back = new GameObject("Back").transform;
            back.SetParent(root.transform, false);
            back.localPosition = Vector3.down * (Thickness * 0.5f + 0.001f);
            back.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            if (config.CardModel != null && config.CardBackMaterial != null)
            {
                CardMesh(back, config, config.CardBackMaterial, config.CardBackModelRotation); // рубашка из модели карты и материала
            }
            else
            {
                Quad(back, "Fill", Vector2.zero, Size * 0.94f, config.CardBackColor);
                Quad(back, "Frame", Vector2.zero, Size * 0.8f, config.CardBackOrnamentColor, 0.0005f);
                Quad(back, "Inner", Vector2.zero, Size * 0.76f, config.CardBackColor, 0.001f);
                var eye = Quad(back, "Eye", Vector2.zero, new Vector2(0.36f, 0.36f), config.CardBackOrnamentColor, 0.0015f);
                eye.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Quad(back, "Pupil", Vector2.zero, new Vector2(0.14f, 0.14f), config.CardBackColor, 0.002f);
            }

            card.SetFaceUp(false);
            return card;
        }

        /// <summary>Нарисовать лицо карты (вызывается, когда карта открывается).</summary>
        public void Reveal(CardData card, VisualConfig config)
        {
            CardId = card.Id;
            name = $"Card {card.Id}";

            var front = new GameObject("Front").transform;
            front.SetParent(transform, false);
            front.localPosition = Vector3.up * (Thickness * 0.5f + 0.001f);
            front.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var ink = config.PaperInkColor;
            var art = config.ArtFor(card.Id);
            var faceMaterial = config.MaterialFor(card.Id);
            if (config.CardModel != null && faceMaterial != null) CardMesh(front, config, faceMaterial, config.CardFaceModelRotation);
            else if (art != null) ArtFace(front, art, config);
            else
            {
                Quad(front, "Frame", Vector2.zero, Size * 0.92f, ink * 0.6f + config.PaperColor * 0.4f);
                Quad(front, "Paper", Vector2.zero, Size * 0.88f, config.PaperColor, 0.0005f);
            }

            Quad(front, "CostBadge", new Vector2(-0.36f, 0.56f), new Vector2(0.26f, 0.26f), config.CostBadgeColor, 0.001f);
            Text(front, "Cost", card.ManaCost.ToString(), new Vector2(-0.36f, 0.56f), new Vector2(0.26f, 0.26f), 2.2f, Color.white, true);
            Text(front, "Name", card.DisplayName, new Vector2(0.09f, 0.56f), new Vector2(0.68f, 0.2f), 1.5f, ink, true, 0.8f);

            Text(front, "Description", CardText.Describe(card), new Vector2(0f, -0.33f), new Vector2(0.84f, 0.28f), 1.3f, ink, false, 0.6f);
            Text(front, "Stats", card.Kind == CardKind.Unit ? $"АТК {card.UnitStats.Attack}  |  HP {card.UnitStats.MaxHp}" : "Способность",
                new Vector2(0f, -0.56f), new Vector2(0.84f, 0.16f), 1.3f, ink, true, 0.7f);

            // Карта из присланных картинок — без анимированной модели: картинка и есть иллюстрация.
            if (card.Kind == CardKind.Unit && art == null) CreateModel(card, config);
            else if (card.Kind != CardKind.Unit) CreateAreaDiagram(front, card, config);

            SetFaceUp(_faceUp);
        }

        public void SetFaceUp(bool faceUp)
        {
            _faceUp = faceUp;
            transform.localRotation = Quaternion.Euler(0f, faceUp ? _faceUpYaw : _faceDownYaw, faceUp ? 0f : _faceDownRoll);
            if (_model != null) _model.gameObject.SetActive(faceUp);
        }

        /// <summary>Перелёт в точку с подъёмом по дуге; при flip карта переворачивается в полёте.</summary>
        public IEnumerator MoveTo(Vector3 worldPosition, float scale, float seconds, bool? faceUp = null, float arc = 0.6f)
        {
            var startPos = transform.position;
            var startScale = transform.localScale.x;
            float startRoll = _faceUp ? 0f : _faceDownRoll;
            bool targetFace = faceUp ?? _faceUp;
            float endRoll = targetFace ? 0f : _faceDownRoll;
            float startYaw = _faceUp ? _faceUpYaw : _faceDownYaw;
            float endYaw = targetFace ? _faceUpYaw : _faceDownYaw;
            bool flips = targetFace != _faceUp;

            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.01f, seconds))
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(startPos, worldPosition, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * arc);
                transform.localScale = Vector3.one * Mathf.Lerp(startScale, scale, k);
                if (flips)
                {
                    transform.localRotation = Quaternion.Euler(0f, Mathf.Lerp(startYaw, endYaw, k), Mathf.Lerp(startRoll, endRoll, k));
                    if (_model != null) _model.gameObject.SetActive(targetFace ? k > 0.5f : k < 0.5f);
                }
                yield return null;
            }

            transform.position = worldPosition;
            transform.localScale = Vector3.one * scale;
            SetFaceUp(targetFace);
        }

        /// <summary>
        /// Модель карты (card.fbx) как плоская пластина размером Size; материал задаёт лицо или рубашку.
        /// Поворот внутри родителя: плоскость модели совпадает с плоскостью родителя (лицо вверх/вниз по его оси).
        /// </summary>
        private static void CardMesh(Transform parent, VisualConfig config, Material material, Vector3 rotation)
        {
            var model = UnityEngine.Object.Instantiate(config.CardModel, parent);
            model.name = "CardModel";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(rotation);
            var filter = model.GetComponentInChildren<MeshFilter>();
            var size = filter != null && filter.sharedMesh != null ? filter.sharedMesh.bounds.size : new Vector3(0.13f, 0f, 0.2f);
            model.transform.localScale = new Vector3(Size.x / size.x, 1f, Size.y / size.z);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
        }

        /// <summary>Лицо — картинка карты из Assets/Assets/Cards. Берётся левая часть текстуры (правая — рубашка), как в руке.</summary>
        private static void ArtFace(Transform front, Texture2D art, VisualConfig config)
        {
            var quad = MaterialFactory.Primitive(PrimitiveType.Quad, "Art", front, MaterialFactory.LitTextured(art));
            quad.transform.localPosition = new Vector3(0f, 0f, -0.0005f);
            quad.transform.localScale = new Vector3(Size.x * 0.96f, Size.y * 0.96f, 1f);
            quad.GetComponent<Renderer>().material.mainTextureScale = new Vector2(config.CardArtFrontWidth, 1f);
        }

        private void CreateModel(CardData card, VisualConfig config)
        {
            var prefab = config.GetModel(card.Id, PlayerId.Left); // на аукционе — модели игрока
            if (prefab == null) return;

            _model = new GameObject("ModelPivot").transform;
            _model.SetParent(transform, false);
            // Фигурка «откинута» к верху карты и смотрит в камеру над столом — читается как иллюстрация.
            _model.localPosition = new Vector3(0f, Thickness * 0.5f + 0.02f, -0.14f);
            _model.localRotation = Quaternion.Euler(-68f, 180f, 0f);
            var visual = config.FindUnit(card.Id);
            _model.localScale = Vector3.one * 0.55f * (visual?.Scale ?? 1f);

            var model = Instantiate(prefab, _model);
            model.name = "Model";
            if (visual != null) TableProps.Tint(model, visual.LeftTint);
            var animator = model.AddComponent<UnitAnimator>();
            animator.Init();
            animator.Play(config.Idle, loop: true);
        }

        /// <summary>Схема области на поле 5×5: какие клетки задевает способность (данные берутся из формы карты).</summary>
        private static void CreateAreaDiagram(Transform front, CardData card, VisualConfig config)
        {
            if (card.Area == null) return;
            const int n = 5;
            var board = new Fortuna.Core.Board(n, n);
            var anchor = new GridPos(n / 2, n / 2);
            var cells = card.Area.GetCells(board, anchor, 0).ToList();

            var color = AreaColor(card, config);
            const float cell = 0.085f;
            var origin = new Vector2(-(n - 1) * cell * 0.5f, 0.1f - (n - 1) * cell * 0.5f);
            foreach (var pos in board.AllCells())
            {
                bool hit = cells.Contains(pos);
                var c = hit ? color : config.PaperInkColor * 0.25f + config.PaperColor * 0.75f;
                c.a = 1f;
                Quad(front, $"Cell {pos.Col},{pos.Row}", origin + new Vector2(pos.Col * cell, pos.Row * cell), Vector2.one * cell * 0.86f, c, 0.001f);
            }
        }

        private static Color AreaColor(CardData card, VisualConfig config)
        {
            var effect = card.Effects.FirstOrDefault();
            switch (effect)
            {
                case DamageEffect _: return config.DamageTextColor * 0.85f;
                case HealEffect _: return config.HealTextColor * 0.7f;
                case StunEffect _: return config.StunColor * 0.85f;
                case AttackBuffEffect _: return config.AttackBadgeColor * 0.85f;
                default: return config.HighlightArea;
            }
        }

        private static Transform Quad(Transform parent, string name, Vector2 position, Vector2 size, Color color, float lift = 0f)
        {
            color.a = 1f;
            var quad = MaterialFactory.Primitive(PrimitiveType.Quad, name, parent, MaterialFactory.Matte(color));
            quad.transform.localPosition = new Vector3(position.x, position.y, -lift);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            return quad.transform;
        }

        private static TextMeshPro Text(Transform parent, string name, string value, Vector2 position, Vector2 size,
            float maxFontSize, Color color, bool bold, float minFontSize = 0.5f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(position.x, position.y, -0.003f);
            var text = go.AddComponent<TextMeshPro>();
            text.rectTransform.sizeDelta = size;
            text.text = value;
            text.color = new Color(color.r, color.g, color.b, 1f);
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = minFontSize;
            text.fontSizeMax = maxFontSize;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }
    }
}
