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
