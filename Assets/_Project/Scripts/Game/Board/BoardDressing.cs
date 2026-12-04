using System.Collections.Generic;
using Fortuna.Game.Config;
using UnityEngine;

namespace Fortuna.Game.Board
{
    /// <summary>
    /// Стены вокруг доски (FIXES «Визуал и аудио» §3): сзади и по бокам, спереди (со стороны камеры) нет.
    /// Чисто вид: случайность не влияет на правила. Дети корня доски — едут вместе с ней.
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
            float halfW = boardSize.x * 0.5f + config.WallGap;
            float halfD = boardSize.y * 0.5f + config.WallGap;

            // Задняя стена (дальняя от камеры, z+) — вдоль X; боковые (x±) — вдоль Z.
            Line(root, config.WallModels, rng, new Vector3(-halfW, 0f, halfD), new Vector3(halfW, 0f, halfD), alongX: true);
            Line(root, config.WallModels, rng, new Vector3(-halfW, 0f, -halfD), new Vector3(-halfW, 0f, halfD), alongX: false);
            Line(root, config.WallModels, rng, new Vector3(halfW, 0f, -halfD), new Vector3(halfW, 0f, halfD), alongX: false);
        }

        private static void Line(Transform root, IReadOnlyList<GameObject> models, System.Random rng, Vector3 from, Vector3 to, bool alongX)
        {
            float total = Vector3.Distance(from, to);
            var first = Object.Instantiate(models[0], root);
            float length = Mathf.Max(0.5f, Length(first));
            Object.Destroy(first);

            int count = Mathf.Max(1, Mathf.CeilToInt(total / length));
            Vector3 dir = (to - from).normalized;
            int previous = -1;
            for (int i = 0; i < count; i++)
            {
                int pick = Pick(models.Count, previous, rng);
                previous = pick;
                var wall = Object.Instantiate(models[pick], root);
                wall.name = $"Wall {pick + 1}";
                wall.transform.localPosition = from + dir * (total * (i + 0.5f) / count);
                wall.transform.localRotation = alongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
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

        /// <summary>Длина модели по её собственной оси X (до поворота): стена — длинная сторона, толщина — по Z.</summary>
        private static float Length(GameObject instance)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return 1f;
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds.size.x;
        }
    }
}
