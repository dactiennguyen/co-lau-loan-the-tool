using System;
using System.Collections.Generic;
using Games.Core.Text;

namespace Games.Core.Map
{
    /// <summary>
    /// Khung hộp thoại NPC của bản làm lại (đơn vị sân khấu, game-server/docs/rules/npc-menu.md#hộp-thoại-của-app): bảng ở đáy màn, chân dung và lời ở
    /// trên, các nút là ô có icon ở dưới. Khác game gốc (một hàng nút 114 × 114 vuốt ngang).
    /// </summary>
    public static class NpcDialogSpec
    {
        public const int PanelW = 638, SideTrim = 16, Pad = 16, Bottom = 6, TopRoom = 8;
        /// <summary>Màn dọc: đáy bảng ở <c>sqg.b()</c> của game gốc = max(2, 60 + R), R là phần dời lên của nút lệnh (docs/remake/portrait-mode.md).</summary>
        public const int VerticalBottomMin = 2, VerticalBottomBase = 60, VerticalPad = 12;

        public const int PortraitGap = 8, StripTop = 48, StripGap = 8, StripPad = 9, StripMinH = 40;
        public const int CornerButton = 36, CornerGap = 2;

        /// <summary>Ô có icon: màn ngang 96 rộng, tối đa 6 ô một hàng; màn dọc 3 cột chia đều. Tên ô dài thì cả menu dùng dải tên hai dòng.</summary>
        public const int Gap = 6, TileW = 96, TileH = 98, TileTwoLineH = 110, TileColumns = 6, VerticalColumns = 3;
        public const int CaptionH = 21, CaptionTwoLineH = 34, CaptionGap = 4, CaptionTextPad = 4;

        /// <summary>Menu không có icon nào (OK, bậc chế tạo, các dòng Đổi Kim…): nút chữ thấp.</summary>
        public const int TextH = 46, TextMaxW = 198, TextMinW = 150, TextColumns = 3, VerticalTextColumns = 2;

        /// <summary>Số hàng nhìn thấy trước khi phải cuộn (lẻ nửa hàng để thấy còn nút ở dưới).</summary>
        public const double TileRows = 2, VerticalTileRows = 3.5, TextRows = 3.5, VerticalTextRows = 6.5;
    }

    /// <summary>Một nút hộp thoại NPC đã sẵn sàng để vẽ: dòng của server, tên trên nút, khoá ảnh icon (null: nút chữ).</summary>
    public readonly struct NpcTile
    {
        public NpcTile(NpcRow row, string caption, string? icon)
        {
            Row = row;
            Caption = caption;
            Icon = icon;
        }

        public NpcRow Row { get; }
        public string Caption { get; }
        public string? Icon { get; }
    }

    /// <summary>
    /// Nút hiện của một menu server gửi: tên gọn, icon theo nhãn (<see cref="ServerTextSpec.NpcMenu"/>), hai dòng Nâng cấp [Thường] / [Cẩn thận]
    /// gộp một ô (đổi kiểu trong cửa sổ), bỏ dòng "Đóng" vì hộp thoại có nút X (trừ khi chỉ còn dòng đó).
    /// </summary>
    public static class NpcTiles
    {
        public static List<NpcTile> Of(IReadOnlyList<NpcRow>? rows)
        {
            var tiles = new List<NpcTile>();
            if (rows == null) return tiles;
            bool upgrade = false;
            foreach (NpcRow row in rows)
            {
                string label = Plain(row.Label);
                if (label == ServerTextSpec.NpcMenu.Close) continue;
                if (IsUpgrade(label))
                {
                    if (upgrade) continue;
                    upgrade = true;
                    tiles.Add(new NpcTile(row, ServerTextSpec.Smith.MenuUpgradeRoot, IconOf(label)));
                    continue;
                }
                tiles.Add(new NpcTile(row, Caption(label), IconOf(label)));
            }
            if (tiles.Count == 0)
                foreach (NpcRow row in rows) tiles.Add(new NpcTile(row, Caption(Plain(row.Label)), null));
            return tiles;
        }

        static bool IsUpgrade(string label) => label == ServerTextSpec.Smith.MenuUpgrade[0] || label == ServerTextSpec.Smith.MenuUpgrade[1];

        /// <summary>Nhãn viết trên một dòng ("Nón Nam\n[Xu]" → "Nón Nam [Xu]").</summary>
        public static string Plain(string? label) => (label ?? "").Replace("\r", "").Replace('\n', ' ').Trim();

        static string Caption(string label)
        {
            if (ServerTextSpec.NpcMenu.Captions.TryGetValue(label, out string name)) return name;
            return label.EndsWith(ServerTextSpec.NpcMenu.XuSuffix, StringComparison.Ordinal)
                ? label.Substring(0, label.Length - ServerTextSpec.NpcMenu.XuSuffix.Length)
                : label;
        }

        static string? IconOf(string label) =>
            ServerTextSpec.NpcMenu.Icons.TryGetValue(label, out string key) ? key
            : label.StartsWith(ServerTextSpec.NpcMenu.LeavePrefix, StringComparison.Ordinal) ? ServerTextSpec.NpcMenu.LeaveIcon
            : null;
    }

    /// <summary>Lưới nút của hộp thoại NPC: số cột, cỡ ô, phần nhìn thấy; hàng cuối thiếu ô thì nằm giữa.</summary>
    public readonly struct NpcDialogGrid
    {
        readonly int _count;

        public NpcDialogGrid(int count, int columns, float cellW, float cellH, float width, double visibleRows)
        {
            _count = count;
            Columns = Math.Max(1, columns);
            CellW = cellW;
            CellH = cellH;
            Width = width;
            Rows = count <= 0 ? 0 : (count + Columns - 1) / Columns;
            float most = (float)(visibleRows * (cellH + NpcDialogSpec.Gap)) - NpcDialogSpec.Gap;
            ViewH = Math.Min(ContentH(Rows, cellH), most);
        }

        public int Columns { get; }
        public int Rows { get; }
        public float CellW { get; }
        public float CellH { get; }
        public float Width { get; }
        public float ViewH { get; }
        public float FullH => ContentH(Rows, CellH);

        static float ContentH(int rows, float cellH) => rows <= 0 ? 0 : rows * (cellH + NpcDialogSpec.Gap) - NpcDialogSpec.Gap;

        /// <summary>Góc trên trái của ô <paramref name="i"/> trong lưới.</summary>
        public (float x, float y) Cell(int i)
        {
            int row = i / Columns, inRow = Math.Min(Columns, _count - row * Columns);
            float rowW = inRow * (CellW + NpcDialogSpec.Gap) - NpcDialogSpec.Gap;
            return ((Width - rowW) / 2 + i % Columns * (CellW + NpcDialogSpec.Gap), row * (CellH + NpcDialogSpec.Gap));
        }
    }

    public static class NpcDialogLayout
    {
        public static int PanelW(int stageW, bool portrait) =>
            portrait ? stageW - NpcDialogSpec.SideTrim : Math.Min(NpcDialogSpec.PanelW, stageW - NpcDialogSpec.SideTrim);

        public static int PanelX(int stageW, bool portrait) => (stageW - PanelW(stageW, portrait)) / 2;

        /// <summary>Đáy bảng tính từ đáy màn; <paramref name="lift"/> = R của nút lệnh HUD khi màn dọc.</summary>
        public static int Bottom(bool portrait, int lift) =>
            portrait ? Math.Max(NpcDialogSpec.VerticalBottomMin, NpcDialogSpec.VerticalBottomBase + lift) : NpcDialogSpec.Bottom;

        public static int Pad(bool portrait) => portrait ? NpcDialogSpec.VerticalPad : NpcDialogSpec.Pad;

        /// <summary>Bề rộng một ô có icon (để đo tên ô có vừa một dòng không trước khi chọn chiều cao).</summary>
        public static float TileW(int panelW, bool portrait)
        {
            if (!portrait) return NpcDialogSpec.TileW;
            const int n = NpcDialogSpec.VerticalColumns;
            return (panelW - 2 * NpcDialogSpec.VerticalPad - (n - 1) * NpcDialogSpec.Gap) / (float)n;
        }

        /// <summary>Số cột khi mỗi hàng nhiều nhất <paramref name="most"/> nút, chia đều các hàng: 7 ô là 4 + 3, bốn nút là 2 + 2.</summary>
        static int Even(int count, int most)
        {
            if (count <= most) return Math.Max(1, count);
            int rows = (count + most - 1) / most;
            return (count + rows - 1) / rows;
        }

        public static NpcDialogGrid Tiles(int panelW, int count, bool portrait, bool twoLines)
        {
            float w = TileW(panelW, portrait), inner = panelW - 2 * Pad(portrait);
            int most = Math.Max(1, (int)((inner + NpcDialogSpec.Gap) / (w + NpcDialogSpec.Gap)));
            return new NpcDialogGrid(count, Even(count, most), w, twoLines ? NpcDialogSpec.TileTwoLineH : NpcDialogSpec.TileH, inner,
                portrait ? NpcDialogSpec.VerticalTileRows : NpcDialogSpec.TileRows);
        }

        /// <summary>Nút chữ; <paramref name="widest"/> là bề rộng nút cần cho tên dài nhất (gồm lề).</summary>
        public static NpcDialogGrid Texts(int panelW, int count, bool portrait, float widest)
        {
            float inner = panelW - 2 * Pad(portrait);
            float want = Math.Max(NpcDialogSpec.TextMinW, widest);
            int most = portrait ? NpcDialogSpec.VerticalTextColumns : NpcDialogSpec.TextColumns;
            int fit = Math.Max(1, (int)((inner + NpcDialogSpec.Gap) / (want + NpcDialogSpec.Gap)));
            int columns = Even(count, Math.Min(most, fit));
            float cell = (inner - (columns - 1) * NpcDialogSpec.Gap) / columns;
            float w = Math.Min(cell, Math.Max(want, NpcDialogSpec.TextMaxW));
            return new NpcDialogGrid(count, columns, w, NpcDialogSpec.TextH, inner, portrait ? NpcDialogSpec.VerticalTextRows : NpcDialogSpec.TextRows);
        }
    }
}
