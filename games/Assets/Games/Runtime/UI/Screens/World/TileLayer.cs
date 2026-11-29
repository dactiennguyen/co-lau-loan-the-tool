using Games.Core.World;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Một lớp ô của bản đồ vẽ bằng một mesh: mỗi ô có mã khác 0 là một hình vuông lấy ô (mã − 1) của tileset 96 px.
    /// Gốc ở góc trên-trái (pivot 0, 1), y hướng xuống theo hàng. Toạ độ UV lùi vào nửa điểm ảnh để lọc bilinear không
    /// lấy màu ô bên cạnh.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TileLayer : MaskableGraphic
    {
        byte[] codes;
        int rows, cols;
        float cell;
        Texture2D tileset;

        public override Texture mainTexture => tileset != null ? tileset : s_WhiteTexture;

        /// <summary>Vẽ lưới <paramref name="layer"/> (rows × cols mã) với mỗi ô rộng <paramref name="cellSize"/> đơn vị giao diện.</summary>
        public void Show(byte[] layer, int rows, int cols, Texture2D texture, float cellSize)
        {
            codes = layer;
            this.rows = rows;
            this.cols = cols;
            tileset = texture;
            cell = cellSize;
            rectTransform.pivot = new Vector2(0, 1);
            rectTransform.sizeDelta = new Vector2(cols * cell, rows * cell);
            raycastTarget = false;
            SetAllDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (codes == null || tileset == null) return;
            int perRow = tileset.width / MapLayout.TilesetCell, perCol = tileset.height / MapLayout.TilesetCell;
            float w = tileset.width, h = tileset.height, inset = 0.5f;
            Color32 c = color;
            for (int r = 0; r < rows; r++)
            for (int col = 0; col < cols; col++)
            {
                int code = codes[r * cols + col];
                if (code <= 0 || code > perRow * perCol) continue;
                (int cx, int cy) = MapLayout.Cell(code, perRow);
                float u0 = (cx * MapLayout.TilesetCell + inset) / w, u1 = ((cx + 1) * MapLayout.TilesetCell - inset) / w;
                float v1 = 1 - (cy * MapLayout.TilesetCell + inset) / h, v0 = 1 - ((cy + 1) * MapLayout.TilesetCell - inset) / h;
                float x0 = col * cell, x1 = x0 + cell, y1 = -r * cell, y0 = y1 - cell;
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
