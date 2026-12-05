using System.Collections.Generic;
using Fortuna.Game.Config;
using UnityEngine;

namespace Fortuna.Game.Util
{
    /// <summary>
    /// Общий реквизит «тёмного стола» (GDD §5): столешница, свечи с живым светом, декор из паков.
    /// Аукцион и бой стоят на одном столе — переход между ними (этап 8) не меняет обстановку.
    /// </summary>
    public static class TableProps
    {
        public static Transform Tabletop(Transform parent, Vector3 center, Vector2 size, VisualConfig config)
        {
            size.x += config.TableExtraWidth;
            Material material;
            if (config.TableTexture != null)
            {
                // Своя копия материала: повторение зависит от размера этого стола. Матовый, как всё в ретро-виде.
                material = new Material(MaterialFactory.LitTextured(config.TableTexture)) { name = "Table " + config.TableTexture.name };
                float tile = Mathf.Max(0.5f, config.TableTextureTile);
                material.SetTextureScale("_BaseMap", new Vector2(size.x / tile, size.y / tile));
                material.SetFloat("_Smoothness", 0.05f);
                material.SetFloat("_Metallic", 0f);
            }
            else material = MaterialFactory.Lit(config.TableColor);
            var table = MaterialFactory.Primitive(PrimitiveType.Cube, "Table", parent, material);
            table.transform.localPosition = center + Vector3.down * 0.15f;
            table.transform.localScale = new Vector3(size.x, 0.3f, size.y);

            var floor = MaterialFactory.Primitive(PrimitiveType.Cube, "Floor", parent, MaterialFactory.Lit(config.TableColor * 0.35f));
            floor.transform.localPosition = center + Vector3.down * 0.9f;
            floor.transform.localScale = new Vector3(60f, 0.2f, 40f);
            return table.transform;
        }

        public static void Candles(Transform parent, IReadOnlyList<Vector3> positions, VisualConfig config)
        {
            for (int i = 0; i < positions.Count; i++)
                Candle(parent, positions[i], 0.45f + (i * 37 % 5) * 0.09f, i, config);
        }

        public static void Candle(Transform parent, Vector3 position, float height, int index, VisualConfig config)
        {
            var root = new GameObject($"Candle {index}").transform;
            root.SetParent(parent, false);
            root.localPosition = position;

            var wax = MaterialFactory.Primitive(PrimitiveType.Cylinder, "Wax", root, MaterialFactory.Lit(config.CandleColor));
            wax.transform.localScale = new Vector3(0.24f, height * 0.5f, 0.24f);
            wax.transform.localPosition = Vector3.up * height * 0.5f;

            var flame = MaterialFactory.Primitive(PrimitiveType.Sphere, "Flame", root, MaterialFactory.Transparent(new Color(1f, 0.8f, 0.35f, 0.95f)));
            flame.transform.localScale = new Vector3(0.09f, 0.17f, 0.09f);
            flame.transform.localPosition = Vector3.up * (height + 0.1f);

            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = Vector3.up * (height + 0.35f);
            light.type = LightType.Point;
            light.color = config.CandleLightColor;
            light.range = 7f;
            light.intensity = 2.2f;
            light.shadows = LightShadows.None;
            root.gameObject.AddComponent<CandleFlicker>().Init(light, flame.transform, index);
        }

        public static void Decor(Transform parent, IEnumerable<DecorItem> items, Vector3 offset)
        {
            foreach (var item in items)
            {
                if (item?.Model == null) continue;
                var decor = Object.Instantiate(item.Model, parent);
                decor.transform.localPosition = item.Position + offset;
                decor.transform.localRotation = Quaternion.Euler(0f, item.RotationY, 0f);
                decor.transform.localScale = Vector3.one * item.Scale;
            }
        }

        /// <summary>Перекрасить модель (умножение цвета) без копирования материалов — различает типы юнитов на общей модели.</summary>
        public static void Tint(GameObject model, Color tint)
        {
            if (tint == Color.white) return;
            var block = new MaterialPropertyBlock();
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                renderer.GetPropertyBlock(block);
                block.SetColor("_BaseColor", tint);
                block.SetColor("_Color", tint);
                renderer.SetPropertyBlock(block);
            }
        }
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
