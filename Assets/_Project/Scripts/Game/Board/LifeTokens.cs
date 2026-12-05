using System.Collections.Generic;
using Fortuna.Game.Config;
using UnityEngine;

namespace Fortuna.Game.Board
{
    /// <summary>
    /// Инкубаторы матча — по одному на возможный раунд (при игре до двух побед их три), стоят в ряд на столе.
    /// Активный (текущий раунд) подсвечен снизу; проигранный раунд ломает свой инкубатор, выигранный оставляет целым.
    /// Только вид: правил и состояния не касается. Видны на аукционе и в бою.
    /// </summary>
    public sealed class LifeTokens
    {
        private readonly List<Slot> _slots = new List<Slot>();
        private float _auctionX, _battleX;

        private sealed class Slot
        {
            public GameObject Intact;
            public GameObject Broken;
            public GameObject Glow;
        }

        public LifeTokens(Transform table, VisualConfig config, int count)
        {
            if (config.IncubatorModel == null) return;
            _auctionX = config.IncubatorOrigin.x;
            _battleX = config.IncubatorBattleX;
            for (int i = 0; i < count; i++)
            {
                // Ряд вдоль Z — слева от доски, между её краем и краем стола.
                var position = config.IncubatorOrigin + Vector3.forward * (i * config.IncubatorSpacing);
                var slot = new Slot();

                var root = new GameObject($"Incubator {i + 1}").transform;
                root.SetParent(table, false);
                root.localPosition = position;
                root.localScale = Vector3.one * config.IncubatorScale;

                slot.Intact = Object.Instantiate(config.IncubatorModel, root);
                slot.Intact.name = "Intact";
                slot.Intact.transform.localRotation = Quaternion.Euler(0f, config.IncubatorYaw, 0f);
                ApplyLook(slot.Intact, config);
                if (config.IncubatorBrokenModel != null)
                {
                    slot.Broken = Object.Instantiate(config.IncubatorBrokenModel, root);
                    slot.Broken.name = "Broken";
                    slot.Broken.transform.localRotation = Quaternion.Euler(0f, config.IncubatorYaw, 0f);
                    ApplyLook(slot.Broken, config);
                    slot.Broken.SetActive(false);
                }
                slot.Glow = BuildGlow(root, config.IncubatorGlowColor);
                slot.Glow.SetActive(false);
                _slots.Add(slot);
            }
        }

        /// <summary>Подсветка снизу: светящийся диск под основанием и тёплый свет, чуть мерцает.</summary>
        private static GameObject BuildGlow(Transform parent, Color color)
        {
            var glow = new GameObject("Glow");
            glow.transform.SetParent(parent, false);

            var disc = Util.MaterialFactory.Primitive(PrimitiveType.Cylinder, "Disc", glow.transform, Util.MaterialFactory.Transparent(new Color(color.r, color.g, color.b, 0.75f)));
            disc.transform.localPosition = Vector3.up * 0.012f;
            disc.transform.localScale = new Vector3(0.95f, 0.004f, 0.95f);

            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(glow.transform, false);
            light.transform.localPosition = Vector3.up * 0.12f;
            light.type = LightType.Point;
            light.color = color;
            light.range = 1.6f;
            light.intensity = 2.2f;
            light.shadows = LightShadows.None;
            glow.AddComponent<GlowPulse>().Light = light;
            return glow;
        }

        /// <summary>Натягивает текстуру на корпус; стекло (Glass) не трогаем.</summary>
        private static void ApplyLook(GameObject model, VisualConfig config)
        {
            Material replacement = config.IncubatorMaterial;
            if (replacement == null && config.IncubatorTexture != null) replacement = Util.MaterialFactory.LitTextured(config.IncubatorTexture);
            if (replacement == null) return;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int m = 0; m < materials.Length; m++)
                {
                    if (materials[m] == null || materials[m].name.Contains("Glass")) continue;
                    materials[m] = replacement;
                }
                renderer.sharedMaterials = materials;
            }
        }

        /// <summary>Ряд стоит левее на аукционе (рядом с панелью игрока) и ближе к доске в бою (доска и стены шире в кадре).</summary>
        public void SetBattle(bool battle)
        {
            foreach (var slot in _slots)
            {
                var root = slot.Intact.transform.parent;
                var p = root.localPosition;
                p.x = battle ? _battleX : _auctionX;
                root.localPosition = p;
            }
        }

        /// <param name="lost">Итог каждого сыгранного раунда по порядку: true — проигран (инкубатор сломан), false — выигран.</param>
        /// <param name="active">Номер подсвеченного инкубатора (текущий раунд); -1 — подсветки нет (матч окончен).</param>
        public void Show(IReadOnlyList<bool> lost, int active)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                bool broken = i < lost.Count && lost[i];
                var slot = _slots[i];
                if (slot.Intact != null) slot.Intact.SetActive(!broken || slot.Broken == null);
                if (slot.Broken != null) slot.Broken.SetActive(broken);
                if (slot.Glow != null) slot.Glow.SetActive(i == active);
            }
        }

        private sealed class GlowPulse : MonoBehaviour
        {
            public Light Light;
            private void Update()
            {
                if (Light != null) Light.intensity = 2.2f + Mathf.Sin(Time.time * 3f) * 0.5f;
            }
        }
    }
}
