using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Cửa sổ Sự kiện Noel (docs/app/hud-windows.md#sự-kiện-noel), phần thêm của bản làm lại: khung Dialog của game, bốn thẻ. Toạ độ tính từ
    /// góc khung; trong một dòng thì tính từ góc dòng.
    /// </summary>
    public static class HudSnowSpec
    {
        const float Pad = 30, Top = 54, Gap = 8;

        public const float TitleSize = 16, TextSize = 14, CountSize = 12;
        /// <summary>Ảnh Người Tuyết theo mốc đắp: <c>ui/snow_stage_0</c> tới <c>_4</c>, 256 × 256.</summary>
        public const string StagePrefix = "ui/snow_stage_";

        public static class Tabs
        {
            public const float Y = Top, H = 34, Gap = 8;
            /// <summary>Chấm đỏ ở góc phải trên của thẻ, lùi vào chừng này.</summary>
            public const float DotInset = 2, DotSize = 14;
        }

        /// <summary>Một loại hộp: ảnh hộp, tên, dòng số chế được, dòng phí và số đã chế trong cả đợt (bên phải), nút Chế tạo; hàng nguyên liệu ở dưới.</summary>
        public static class Recipe
        {
            public const float H = 142, Gap = 8, Pad = 12, Icon = 54, TextX = Pad + Icon + 10, NameY = 12, NameH = 20, CraftableY = 33, FeeY = 50, LineH = 17;
            public const float ButtonW = 92, ButtonH = 34, ButtonY = 12;
            public const float LimitW = 140;
            public const float MaterialY = 74, Cell = 42, Step = 52, CountY = MaterialY + Cell + 1, CountH = 16;
        }

        /// <summary>Hoa Tuyết dưới danh sách hộp: ảnh, số đang có, giá và số còn mua được, hai nút.</summary>
        public static class Token
        {
            public const float Pad = 10, Icon = 48, TextX = Pad + Icon + 10, OwnedY = 12, LineY = 33, LineH = 20, ButtonW = 112, ButtonH = 34, ButtonGap = 8;
            public const float ButtonRight = Pad + 2;
        }

        /// <summary>Một mốc: nhãn "50 hộp", các ô quà (xuống dòng khi hết chỗ), nút Nhận hay chữ trạng thái.</summary>
        public static class Row
        {
            public const float Pad = 10, LabelW = 84, Cell = 44, Step = 48, ButtonW = 84, ButtonH = 34, Gap = 6;

            public static int Cols(float w) => Mathf.Max(1, (int)((w - 2 * Pad - LabelW - ButtonW - Pad + Step - Cell) / Step));

            public static float H(int items, int cols) => 2 * Pad + Cell + Step * (Mathf.Max(0, items - 1) / cols);
        }

        /// <summary>Đầu danh sách mốc: dòng số đã làm, nút Nhận tất cả, thanh tiến độ.</summary>
        public static class Track
        {
            public const float HeadH = 34, ButtonW = 124, BarY = HeadH + 8, ListY = BarY + 26 + 8;
        }

        /// <summary>Thẻ Quà mốc có nhiều loại hộp: hàng nút chọn bảng (tên hộp) ở đầu, bảng mốc của hộp đang chọn bên dưới.</summary>
        public static class BoxTabs
        {
            public const float H = 34, MaxW = 220, Gap = 8, Below = 10;
        }

        /// <summary>Thẻ Xếp hạng: dòng đầu cột (Hạng, Tên, Số khối), các dòng người chơi (top 3 có huy chương như BXH), dòng của mình ở đáy.</summary>
        public static class Board
        {
            public const float HeadH = 26, RowH = 40, RowGap = 4, MineH = 44, MineGap = 8, Pad = 10;
            public const float RankW = 70, ValueW = 120, NameSize = 16, RankSize = 18, ValueSize = 16, HeadSize = 14;
            /// <summary>Huy chương hạng 1–3 (ảnh của BXH), giữa cột hạng.</summary>
            public const float MedalW = 46, MedalH = 28;
        }

        /// <summary>Cách xếp một hướng màn hình.</summary>
        public sealed class Layout
        {
            public float W, H;
            public float TabW;
            public Rect Time, Body;
            public int RecipeCols;
            public float TokenH;
            /// <summary>Hai nút Hoa Tuyết nằm dưới chữ (dọc) hay bên phải (ngang).</summary>
            public bool TokenButtonsBelow;
            /// <summary>Thẻ Người Tuyết: khung hình và nút đắp, ảnh, số khối đang có, hai nút (trong khung), danh sách mốc.</summary>
            public Rect Snowman, Picture, Owned, BuildOne, BuildAll, BuildList;

            public static Layout Now => StageMode.Portrait ? Portrait : Landscape;

            public static readonly Layout Landscape = MakeLandscape();
            public static readonly Layout Portrait = MakePortrait();

            static Layout MakeLandscape()
            {
                const float w = 780, inner = w - 2 * Pad, bodyY = Top + Tabs.H + 10, bodyH = 316, side = 250;
                const float picture = 190, tabW = 116, tabs = 4 * (tabW + Tabs.Gap);
                return new Layout
                {
                    W = w, H = bodyY + bodyH + 30, TabW = tabW, Time = new Rect(Pad + tabs, Top, inner - tabs, Tabs.H), Body = new Rect(Pad, bodyY, inner, bodyH),
                    RecipeCols = 2, TokenH = 68,
                    Snowman = new Rect(Pad, bodyY, side, bodyH), Picture = new Rect((side - picture) / 2, 8, picture, picture),
                    Owned = new Rect(8, 214, side - 16, 24),
                    BuildOne = new Rect(16, 266, 104, 36), BuildAll = new Rect(side - 16 - 104, 266, 104, 36),
                    BuildList = new Rect(Pad + side + HudSnowSpec.Gap, bodyY, inner - side - HudSnowSpec.Gap, bodyH),
                };
            }

            static Layout MakePortrait()
            {
                const float w = 500, inner = w - 2 * Pad, timeY = Top + Tabs.H + 4, bodyY = timeY + 38, bodyH = 560, top = 196, picture = 180;
                const float right = picture + 24, rightW = inner - right - 12;
                return new Layout
                {
                    W = w, H = bodyY + bodyH + 30, TabW = (inner - 3 * Tabs.Gap) / 4, Time = new Rect(Pad, timeY, inner, 34), Body = new Rect(Pad, bodyY, inner, bodyH),
                    RecipeCols = 1, TokenH = 108, TokenButtonsBelow = true,
                    Snowman = new Rect(Pad, bodyY, inner, top), Picture = new Rect(12, 8, picture, picture),
                    Owned = new Rect(right, 46, rightW, 24),
                    BuildOne = new Rect(right + (rightW - 140) / 2, 92, 140, 36), BuildAll = new Rect(right + (rightW - 140) / 2, 136, 140, 36),
                    BuildList = new Rect(Pad, bodyY + top + HudSnowSpec.Gap, inner, bodyH - top - HudSnowSpec.Gap),
                };
            }
        }
    }
}
