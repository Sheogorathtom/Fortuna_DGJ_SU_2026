using System.Collections.Generic;
using Fortuna.Core;
using Fortuna.Core.Interaction;
using Fortuna.Game.Config;
using Fortuna.Game.Util;
using UnityEngine;

namespace Fortuna.Game.Board
{
    /// <summary>
    /// Доска: плитки, перевод клетка ↔ мир, слой подсветки. Колонки идут по +X, ряды по +Z,
    /// центр доски — в позиции этого объекта. Коллайдер на всю доску — для кликов (этап 5).
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        private VisualConfig _config;
        private Renderer[,] _highlights;

        public int Width { get; private set; }
        public int Height { get; private set; }
        public float CellSize => _config.CellSize;
        public Vector3 Center => transform.position;
        public Vector2 WorldSize => new Vector2(Width * CellSize, Height * CellSize);

        public void Build(int width, int height, VisualConfig config)
        {
            _config = config;
            Width = width;
            Height = height;
            _highlights = new Renderer[width, height];

            var tiles = new GameObject("Tiles").transform;
            tiles.SetParent(transform, false);
            var cells = new GameObject("Cells").transform;
            cells.SetParent(transform, false);
            var highlights = new GameObject("Highlights").transform;
            highlights.SetParent(transform, false);

            for (int row = 0; row < height; row++)
            for (int col = 0; col < width; col++)
            {
                var cell = new GridPos(col, row);
                var prefab = (col + row) % 2 == 0 ? config.TileA : config.TileB;
                if (prefab != null)
                {
                    var tile = Instantiate(prefab, GridToWorld(cell), Quaternion.identity, tiles);
                    tile.name = $"Tile {cell}";
                    tile.transform.localScale = Vector3.one * config.CellSize;
                }

                var tint = (col + row) % 2 == 0 ? config.CellTintA : config.CellTintB;
                var cellQuad = MaterialFactory.Primitive(PrimitiveType.Quad, $"Cell {cell}", cells, MaterialFactory.Transparent(tint));
                cellQuad.transform.position = GridToWorld(cell) + Vector3.up * 0.01f;
                cellQuad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                cellQuad.transform.localScale = Vector3.one * config.CellSize * config.CellInset;

                var quad = MaterialFactory.Primitive(PrimitiveType.Quad, $"Highlight {cell}", highlights, MaterialFactory.Transparent(Color.clear));
                quad.transform.position = GridToWorld(cell) + Vector3.up * 0.02f;
                quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                quad.transform.localScale = Vector3.one * config.CellSize; // впритык: соседние клетки области без щелей
                var renderer = quad.GetComponent<Renderer>();
                renderer.enabled = false;
                _highlights[col, row] = renderer;
            }

            var collider = gameObject.AddComponent<BoxCollider>();
            collider.size = new Vector3(WorldSize.x, 0.05f, WorldSize.y);
            collider.center = Vector3.down * 0.025f;
        }

        public Vector3 GridToWorld(GridPos pos) =>
            transform.position + new Vector3(
                (pos.Col - (Width - 1) * 0.5f) * CellSize,
                0f,
                (pos.Row - (Height - 1) * 0.5f) * CellSize);

        public bool TryWorldToGrid(Vector3 world, out GridPos pos)
        {
            var local = world - transform.position;
            int col = Mathf.RoundToInt(local.x / CellSize + (Width - 1) * 0.5f);
            int row = Mathf.RoundToInt(local.z / CellSize + (Height - 1) * 0.5f);
            pos = new GridPos(col, row);
            return col >= 0 && col < Width && row >= 0 && row < Height;
        }

        public void Highlight(IEnumerable<GridPos> cells, Color color)
        {
            var material = MaterialFactory.Transparent(color);
            foreach (var cell in cells)
            {
                if (cell.Col < 0 || cell.Col >= Width || cell.Row < 0 || cell.Row >= Height) continue;
                var renderer = _highlights[cell.Col, cell.Row];
                renderer.sharedMaterial = material;
                renderer.enabled = true;
            }
        }

        public void ClearHighlights()
        {
            foreach (var renderer in _highlights) renderer.enabled = false;
            for (int i = 0; i < _usedOutlines; i++) _outlines[i].enabled = false;
            _usedOutlines = 0;
            HideArrow();
        }

        // ---------- Области с общим контуром (итерация 2, §2.1) ----------

        private readonly List<LineRenderer> _outlines = new List<LineRenderer>();
        private int _usedOutlines;
        private LineRenderer _arrowBody;
        private LineRenderer _arrowHead;

        /// <summary>Залить клетки без щелей и обвести область общим контуром (соседние клетки — одна область).</summary>
        public void ShowRegion(IEnumerable<GridPos> cells, Color fill, Color outline)
        {
            var list = new List<GridPos>();
            foreach (var cell in cells)
                if (cell.Col >= 0 && cell.Col < Width && cell.Row >= 0 && cell.Row < Height) list.Add(cell);
            if (list.Count == 0) return;

            Highlight(list, fill);
            foreach (var loop in RegionOutline.Build(list))
            {
                var line = NextOutline();
                line.startColor = line.endColor = outline;
                line.widthMultiplier = _config.OutlineWidth * CellSize;
                line.positionCount = loop.Count;
                for (int i = 0; i < loop.Count; i++) line.SetPosition(i, CornerToWorld(loop[i]) + Vector3.up * 0.03f);
                line.enabled = true;
            }
        }

        /// <summary>Стрелка по центрам клеток маршрута: от клетки юнита до цели, с наконечником.</summary>
        public void ShowArrow(GridPos origin, IReadOnlyList<GridPos> steps, Color color)
        {
            HideArrow();
            if (steps == null || steps.Count == 0) return;
            EnsureArrow();

            var points = new List<Vector3> { GridToWorld(origin) };
            foreach (var step in steps) points.Add(GridToWorld(step));
            for (int i = 0; i < points.Count; i++) points[i] += Vector3.up * 0.04f;

            // Тело заканчивается у основания наконечника.
            float headLength = _config.ArrowHeadSize * CellSize;
            var tip = points[points.Count - 1];
            var beforeTip = points[points.Count - 2];
            var direction = (tip - beforeTip).normalized;
            var headBase = tip - direction * headLength;
            points[points.Count - 1] = headBase;

            _arrowBody.positionCount = points.Count;
            _arrowBody.SetPositions(points.ToArray());
            _arrowBody.widthMultiplier = _config.ArrowWidth * CellSize;
            _arrowBody.startColor = _arrowBody.endColor = color;

            _arrowHead.positionCount = 2;
            _arrowHead.SetPosition(0, headBase);
            _arrowHead.SetPosition(1, tip);
            _arrowHead.widthMultiplier = _config.ArrowHeadSize * CellSize;
            _arrowHead.startColor = _arrowHead.endColor = color;

            _arrowBody.enabled = true;
            _arrowHead.enabled = true;
        }

        public void HideArrow()
        {
            if (_arrowBody != null) _arrowBody.enabled = false;
            if (_arrowHead != null) _arrowHead.enabled = false;
        }

        /// <summary>Угол сетки (c, r) — левый нижний угол клетки (c, r) — в мире.</summary>
        private Vector3 CornerToWorld(GridPos corner) =>
            GridToWorld(corner) - new Vector3(CellSize * 0.5f, 0f, CellSize * 0.5f);

        private LineRenderer NextOutline()
        {
            if (_usedOutlines == _outlines.Count)
            {
                var line = CreateLine($"Outline {_outlines.Count}");
                line.loop = true;
                line.numCornerVertices = 0;
                _outlines.Add(line);
            }
            return _outlines[_usedOutlines++];
        }

        private void EnsureArrow()
        {
            if (_arrowBody != null) return;
            _arrowBody = CreateLine("Arrow");
            _arrowBody.numCornerVertices = 4;
            _arrowBody.numCapVertices = 2;
            _arrowHead = CreateLine("Arrow Head");
            _arrowHead.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        }

        /// <summary>Линия лежит плашмя на доске (смотрит вверх), рисуется поверх плиток.</summary>
        private LineRenderer CreateLine(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.alignment = LineAlignment.TransformZ;
            line.sharedMaterial = MaterialFactory.Transparent(Color.white);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
