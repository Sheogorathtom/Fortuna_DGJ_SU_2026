using System.Collections.Generic;
using Fortuna.Game.Config;
using UnityEngine;

namespace Fortuna.Game.Board
{
    /// <summary>
    /// Стены вокруг доски (FIXES «Визуал и аудио» §3): сзади и по бокам, спереди (со стороны камеры) нет.
    /// Стоят впритык к краю доски (WallGap) и уменьшены (WallScale). Чисто вид: случайность не влияет на правила.
    /// Дети корня доски — едут вместе с ней.
    /// </summary>
    public static class BoardDressing
    {
        /// <param name="boardSize">WorldSize доски: x — ширина, y — глубина (по оси Z мира).</param>
        public static void BuildWalls(Transform board, Vector2 boardSize, VisualConfig config)
        {
            if (config == null || config.WallModels == null || config.WallModels.Count == 0) return;

            var root = new GameObject("Walls").transform;
            root.SetParent(board, false);
            var rng = new System.Random();
            var sample = Measure(config.WallModels[0], config.WallScale);
            float halfW = boardSize.x * 0.5f + config.WallGap + sample.thickness * 0.5f;
            float halfD = boardSize.y * 0.5f + config.WallGap + sample.thickness * 0.5f;

            // Задняя стена (дальняя от камеры, z+) — вдоль X; боковые (x±) — вдоль Z.
            Line(root, config, rng, new Vector3(-halfW, 0f, halfD), new Vector3(halfW, 0f, halfD), alongX: true);
            Line(root, config, rng, new Vector3(-halfW, 0f, -halfD), new Vector3(-halfW, 0f, halfD), alongX: false);
            Line(root, config, rng, new Vector3(halfW, 0f, -halfD), new Vector3(halfW, 0f, halfD), alongX: false);
        }

        private static void Line(Transform root, VisualConfig config, System.Random rng, Vector3 from, Vector3 to, bool alongX)
        {
            var models = config.WallModels;
            float total = Vector3.Distance(from, to);
            float length = Mathf.Max(0.1f, Measure(models[0], config.WallScale).length);
            int count = Mathf.Max(1, Mathf.CeilToInt(total / length));
            Vector3 dir = (to - from).normalized;
            int previous = -1;
            for (int i = 0; i < count; i++)
            {
                int pick = Pick(models.Count, previous, rng);
                previous = pick;
                var wall = Object.Instantiate(models[pick], root);
                wall.name = $"Wall {pick + 1}";
                wall.transform.localScale = Vector3.one * config.WallScale;
                wall.transform.localPosition = from + dir * (total * (i + 0.5f) / count);
                wall.transform.localRotation = alongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
                MakeMatte(wall);
            }
        }

        /// <summary>Матовая поверхность (ретро-вид): гладкость 0.1, металл 0. Копия материала — исходный из FBX не меняется.</summary>
        private static void MakeMatte(GameObject model)
        {
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                foreach (var material in renderer.materials)
                {
                    if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.1f);
                    if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
                }
            }
        }

        /// <summary>Случайная модель, не совпадающая с предыдущей (если моделей больше одной).</summary>
        private static int Pick(int count, int previous, System.Random rng)
        {
            if (count == 1) return 0;
            int pick;
            do pick = rng.Next(count); while (pick == previous);
            return pick;
        }

        /// <summary>Размеры модели в мире при данном масштабе: length — по X (длина стены), thickness — по Z.</summary>
        private static (float length, float thickness) Measure(GameObject model, float scale)
        {
            var probe = Object.Instantiate(model);
            probe.transform.localScale = Vector3.one * scale;
            var renderers = probe.GetComponentsInChildren<Renderer>();
            var bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds();
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            Object.Destroy(probe);
            return renderers.Length == 0 ? (1f, 0.2f) : (bounds.size.x, bounds.size.z);
        }
    }
}
