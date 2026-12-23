using Games.Core.Map;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TileLayer : MaskableGraphic
    {
        byte[] _codes;
        int _rows, _cols, _tilesetId;
        float _cell;
        Texture2D _tileset;

        public override Texture mainTexture => _tileset != null ? _tileset : s_WhiteTexture;

        public void Show(byte[] layer, int rows, int cols, int tilesetId, Texture2D texture, float cellSize)
        {
            _codes = layer;
            _rows = rows;
            _cols = cols;
            _tilesetId = tilesetId;
            _tileset = texture;
            _cell = cellSize;
            rectTransform.pivot = new Vector2(0, 1);
            rectTransform.sizeDelta = new Vector2(cols * _cell, rows * _cell);
            raycastTarget = false;
            SetAllDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_codes == null || _tileset == null) return;
            int perRow = _tileset.width / MapSpec.TilesetCell, perCol = _tileset.height / MapSpec.TilesetCell;
            float w = _tileset.width, h = _tileset.height, inset = MapViewSpec.TileUvInset;
            Color32 c = color;
            for (int r = 0; r < _rows; r++)
                for (int col = 0; col < _cols; col++)
                {
                    int code = _codes[r * _cols + col];
                    if (code <= 0 || code > perRow * perCol) continue;
                    (int cx, int cy) = MapLayout.Cell(MapGround.Cell(_tilesetId, code, r, col, perRow * perCol), perRow);
                    float u0 = (cx * MapSpec.TilesetCell + inset) / w, u1 = ((cx + 1) * MapSpec.TilesetCell - inset) / w;
                    float v1 = 1 - (cy * MapSpec.TilesetCell + inset) / h, v0 = 1 - ((cy + 1) * MapSpec.TilesetCell - inset) / h;
                    float x0 = col * _cell, x1 = x0 + _cell, y1 = -r * _cell, y0 = y1 - _cell;
                    int i = vh.currentVertCount;
                    vh.AddVert(new Vector3(x0, y0), c, new Vector2(u0, v0));
                    vh.AddVert(new Vector3(x0, y1), c, new Vector2(u0, v1));
                    vh.AddVert(new Vector3(x1, y1), c, new Vector2(u1, v1));
                    vh.AddVert(new Vector3(x1, y0), c, new Vector2(u1, v0));
                    vh.AddTriangle(i, i + 1, i + 2);
                    vh.AddTriangle(i + 2, i + 3, i);
                }
        }
    }
}
