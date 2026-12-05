using System.Collections.Generic;
using UnityEngine;

namespace Fortuna.Game.Util
{
    /// <summary>Простые материалы для прототипных примитивов (кольца, подсветка, фон значков). Кэшируются по цвету.</summary>
    public static class MaterialFactory
    {
        private static readonly Dictionary<(string, Color), Material> Cache = new Dictionary<(string, Color), Material>();

        /// <summary>Непрозрачный материал с освещением (URP Lit).</summary>
        public static Material Lit(Color color) => Get("Universal Render Pipeline/Lit", color, "_BaseColor");

        private static readonly Dictionary<int, Material> TexturedCache = new Dictionary<int, Material>();

        /// <summary>Освещённый материал с текстурой плитки (белый тинт, текстура как есть).</summary>
        public static Material LitTextured(Texture2D texture)
        {
            if (TexturedCache.TryGetValue(texture.GetInstanceID(), out var cached) && cached != null) return cached;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) { Debug.LogError("Shader 'Universal Render Pipeline/Lit' not found."); return Lit(Color.gray); }
            var material = new Material(shader) { name = "Tile " + texture.name };
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", texture);
            TexturedCache[texture.GetInstanceID()] = material;
            return material;
        }

        /// <summary>Матовый освещённый материал для карт и бумаги: без блика (гладкость 0, не металл).</summary>
        public static Material Matte(Color color)
        {
            var key = ("matte", color);
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) { Debug.LogError("Shader 'Universal Render Pipeline/Lit' not found."); return Lit(color); }
            var material = new Material(shader) { name = $"Matte {color}" };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0f);
            material.SetFloat("_Metallic", 0f);
            Cache[key] = material;
            return material;
        }

        /// <summary>Неосвещённый, поддерживает прозрачность (для подсветки клеток и фона значков).</summary>
        public static Material Transparent(Color color) => Get("Sprites/Default", color, "_Color");

        private static Material Get(string shaderName, Color color, string colorProperty)
        {
            var key = (shaderName, color);
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"Shader '{shaderName}' not found.");
                shader = Shader.Find("Hidden/InternalErrorShader");
            }

            var material = new Material(shader) { name = $"{shaderName} {color}" };
            if (material.HasProperty(colorProperty)) material.SetColor(colorProperty, color);
            material.color = color;
            Cache[key] = material;
            return material;
        }

        /// <summary>Примитив без коллайдера (только для вида).</summary>
        public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }
    }
}
