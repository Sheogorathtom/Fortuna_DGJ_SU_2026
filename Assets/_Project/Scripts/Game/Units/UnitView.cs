using System.Collections;
using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Core.Events;
using Fortuna.Game.Config;
using Fortuna.Game.Util;
using TMPro;
using UnityEngine;

namespace Fortuna.Game.Units
{
    /// <summary>
    /// Внешний вид одного юнита: модель, кольцо цвета стороны, значки ATK/HP и анимации.
    /// Ничего не знает о правилах: его двигают презентеры событий.
    /// </summary>
    public sealed class UnitView : MonoBehaviour
    {
        private VisualConfig _config;
        private Transform _pivot;      // поворот модели
        private Transform _badges;     // поворачивается к камере
        private UnitAnimator _animator;
        private TextMeshPro _attackText;
        private TextMeshPro _hpText;
        private TextMeshPro _stunText;
        private Camera _camera;
        private Renderer _ring;
        private bool _exhausted;

        public UnitId Id { get; private set; }
        public PlayerId Owner { get; private set; }
        public string DefinitionId { get; private set; }

        public static UnitView Create(UnitSpawned spawned, Vector3 position, VisualConfig config, Transform parent)
        {
            var root = new GameObject($"{spawned.DefinitionId} {spawned.UnitId.Value} [{spawned.Owner}]");
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            var view = root.AddComponent<UnitView>();
            view.Init(spawned, config);
            return view;
        }

        private void Init(UnitSpawned spawned, VisualConfig config)
        {
            _config = config;
            _camera = Camera.main;
            Id = spawned.UnitId;
            Owner = spawned.Owner;
            DefinitionId = spawned.DefinitionId;

            _pivot = new GameObject("Pivot").transform;
            _pivot.SetParent(transform, false);
            FaceDefault();

            var visual = config.FindUnit(spawned.DefinitionId);
            var prefab = config.GetModel(spawned.DefinitionId, spawned.Owner);
            if (prefab != null)
            {
                var model = Instantiate(prefab, _pivot);
                model.name = "Model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one * (visual?.Scale ?? 1f);
                // Сторона видна по цвету модели: синие — игрок, красные — бот (сила — SideTintStrength).
                var sideTint = Color.Lerp(Color.white, config.SideColor(spawned.Owner), config.SideTintStrength);
                TableProps.Tint(model, (visual != null ? visual.Tint(spawned.Owner) : Color.white) * sideTint);
                GlowSide(model, config.SideColor(spawned.Owner) * config.SideGlowStrength);
                _animator = model.AddComponent<UnitAnimator>();
                _animator.Init();
                _animator.Play(config.Idle, loop: true);
            }

            var ring = MaterialFactory.Primitive(PrimitiveType.Cylinder, "SideRing", transform, MaterialFactory.Lit(config.SideColor(Owner)));
            ring.transform.localPosition = Vector3.up * 0.01f;
            ring.transform.localScale = new Vector3(0.75f, 0.01f, 0.75f) * config.CellSize;
            _ring = ring.GetComponent<Renderer>();

            CreateBadges(spawned.Attack, spawned.Hp);
        }

        /// <summary>Слабое свечение цвета стороны: тёмная текстура (синий игрок) иначе не окрашивается умножением.</summary>
        private static void GlowSide(GameObject model, Color glow)
        {
            var block = new MaterialPropertyBlock();
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                foreach (var material in renderer.sharedMaterials)
                    if (material != null && material.HasProperty("_EmissionColor")) material.EnableKeyword("_EMISSION");
                renderer.GetPropertyBlock(block);
                block.SetColor("_EmissionColor", glow);
                renderer.SetPropertyBlock(block);
            }
        }

        private void CreateBadges(int attack, int hp)
        {
            _badges = new GameObject("Badges").transform;
            _badges.SetParent(transform, false);
            _badges.localPosition = new Vector3(0f, 0.12f, -0.42f) * _config.CellSize;

            _attackText = CreateBadge("Attack", new Vector3(-0.24f, 0f, 0f), _config.AttackBadgeColor);
            _hpText = CreateBadge("Hp", new Vector3(0.24f, 0f, 0f), _config.HpBadgeColor);
            SetStats(attack, hp);

            _stunText = new GameObject("Stun").AddComponent<TextMeshPro>();
            _stunText.transform.SetParent(_badges, false);
            _stunText.transform.localPosition = new Vector3(0f, 1.35f, 0f) * _config.CellSize; // над головой юнита
            _stunText.rectTransform.sizeDelta = new Vector2(1f, 0.3f);
            _stunText.alignment = TextAlignmentOptions.Center;
            _stunText.fontSize = 2f;
            _stunText.fontStyle = FontStyles.Bold;
            _stunText.color = _config.StunColor;
            _stunText.outlineWidth = 0.25f;
            _stunText.outlineColor = new Color32(0, 0, 0, 220);
            _stunText.text = "STUN";
            _stunText.gameObject.SetActive(false);
        }

        private TextMeshPro CreateBadge(string badgeName, Vector3 offset, Color color)
        {
            var badge = new GameObject(badgeName).transform;
            badge.SetParent(_badges, false);
            badge.localPosition = offset * _config.CellSize;

            var background = MaterialFactory.Primitive(PrimitiveType.Quad, "Background", badge, MaterialFactory.Transparent(new Color(0.05f, 0.05f, 0.08f, 0.85f)));
            background.transform.localScale = Vector3.one * 0.26f * _config.CellSize;
            background.transform.localPosition = new Vector3(0f, 0f, 0.01f);

            var text = new GameObject("Text").AddComponent<TextMeshPro>();
            text.transform.SetParent(badge, false);
            text.rectTransform.sizeDelta = new Vector2(0.3f, 0.3f);
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 2.2f;
            text.fontStyle = FontStyles.Bold;
            text.color = color;
            return text;
        }

        public void SetStats(int attack, int hp)
        {
            _attackText.text = attack.ToString();
            _hpText.text = hp.ToString();
        }

        public void SetHp(int hp) => _hpText.text = hp.ToString();

        public void SetAttack(int attack) => _attackText.text = attack.ToString();

        /// <summary>Значок «СТАН» над плашками юнита.</summary>
        public void SetStunned(bool stunned) => _stunText.gameObject.SetActive(stunned);

        /// <summary>Юнит уже сделал всё, что мог в этот ход: кольцо тускнеет.</summary>
        public void SetExhausted(bool exhausted)
        {
            if (_exhausted == exhausted || _ring == null) return;
            _exhausted = exhausted;
            var color = _config.SideColor(Owner);
            _ring.sharedMaterial = MaterialFactory.Lit(exhausted ? Color.Lerp(color, Color.gray, 0.75f) * 0.6f : color);
        }

        private void LateUpdate()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera != null && _badges != null) _badges.rotation = _camera.transform.rotation;
        }

        // ---------- Анимации (корутины, их запускают презентеры) ----------

        public IEnumerator Appear()
        {
            float duration = _config.SpawnSeconds;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                transform.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, t / duration);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }

        /// <summary>Идёт по клеткам пути — без телепортации.</summary>
        public IEnumerator MoveAlong(IReadOnlyList<Vector3> points)
        {
            _animator?.Play(_config.Walk, loop: true);
            foreach (var target in points)
            {
                Face(target);
                var start = transform.position;
                float duration = _config.MoveSecondsPerCell * Vector3.Distance(start, target) / _config.CellSize;
                for (float t = 0f; t < duration; t += Time.deltaTime)
                {
                    transform.position = Vector3.Lerp(start, target, t / duration);
                    yield return null;
                }
                transform.position = target;
            }
            _animator?.Play(_config.Idle, loop: true);
            FaceDefault();
        }

        public IEnumerator AttackTowards(Vector3 target)
        {
            Face(target);
            float length = _animator != null ? _animator.Play(_config.Attack, loop: false) : 0.4f;
            if (length <= 0f) length = 0.4f;

            var home = transform.position;
            var lunge = home + (target - home).normalized * _config.AttackLunge * _config.CellSize;
            for (float t = 0f; t < length; t += Time.deltaTime)
            {
                float k = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / length));
                transform.position = Vector3.Lerp(home, lunge, k);
                yield return null;
            }
            transform.position = home;
            _animator?.Play(_config.Idle, loop: true);
        }

        public IEnumerator Hit()
        {
            var home = _pivot.localPosition;
            float duration = _config.HitSeconds;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float strength = 0.06f * (1f - t / duration);
                _pivot.localPosition = home + new Vector3(Random.Range(-strength, strength), 0f, Random.Range(-strength, strength));
                yield return null;
            }
            _pivot.localPosition = home;
        }

        public IEnumerator Die()
        {
            float length = _animator != null ? _animator.Play(_config.Die, loop: false) : 0f;
            yield return new WaitForSeconds(length + 0.25f);

            const float fade = 0.3f;
            for (float t = 0f; t < fade; t += Time.deltaTime)
            {
                transform.localScale = Vector3.one * (1f - t / fade);
                yield return null;
            }
            Destroy(gameObject);
        }

        // ---------- Направление взгляда ----------

        /// <summary>Модели Kenney смотрят вдоль +Z; по умолчанию разворачиваем к противнику.</summary>
        private void FaceDefault() =>
            _pivot.rotation = Quaternion.LookRotation(Owner == PlayerId.Left ? Vector3.right : Vector3.left);

        private void Face(Vector3 worldTarget)
        {
            var direction = worldTarget - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f) _pivot.rotation = Quaternion.LookRotation(direction);
        }
    }
}
