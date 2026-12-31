using System;

namespace Games.Core.Map
{
    // docs/remake/map-art.md#đất-trải-mảng-lớn-m30-m31: mỗi mã đất có 12 × 3 ô vẽ, chọn theo cột và hàng trên bản đồ.
    public static class MapGround
    {
        public const int Cols = 12, Rows = 3;

        static readonly int[] Codes = { 1, 2, 3, 4, 6, 9, 10, 11, 12, 13, 19, 27, 28, 29, 33, 34, 35 };

        /// <summary>Số ô thêm vào tileset cho mọi mã đất.</summary>
        public static int Count => Codes.Length * Cols * Rows;

        /// <summary>Ô đầu tiên của phần đất trải mảng trên tileset; 0: tileset không có phần này.</summary>
        public static int First(int tileset) => tileset switch { 20 => 224, 21 => 221, 24 => 218, 25 => 222, _ => 0 };

        /// <param name="cells">số ô của ảnh tileset; ảnh bản cũ không có phần đất trải mảng thì giữ mã gốc.</param>
        public static int Cell(int tileset, int code, int row, int col, int cells)
        {
            int first = First(tileset);
            if (first == 0 || cells < first + Count - 1) return code;
            // 20, 21, 22 là ba hình khác của ô thân 19; ở đây vị trí trên bản đồ đã cho hình khác nhau
            int k = Array.IndexOf(Codes, code >= 20 && code <= 22 ? 19 : code);
            return k < 0 ? code : first + k * Cols * Rows + row % Rows * Cols + col % Cols;
        }
    }
}
