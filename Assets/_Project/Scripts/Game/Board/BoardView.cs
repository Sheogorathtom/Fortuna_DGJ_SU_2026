using System.Collections.Generic;
using Fortuna.Core;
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
                quad.transform.localScale = Vector3.one * config.CellSize * 0.92f;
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
        }
    }
}
