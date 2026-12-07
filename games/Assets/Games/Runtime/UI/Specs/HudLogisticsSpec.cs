using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Bảng Hậu cần (<c>com.g.r.sqcl</c>) và hộp chi tiết Binh pháp (<c>sqco</c>); số đo và nguồn ở
    /// docs/app/events/21-doanh-trai.md#bảng-hậu-cần. Toạ độ tính trong khung 520 × 462, y từ trên xuống.
    /// </summary>
    public static class HudLogisticsSpec
    {
        /// <summary>Khung <c>sqbb</c> như bảng Sứ quân: nội dung 480 × 386 (<c>sqi.c</c>, <c>sqi.d</c> trên Android) tại (20, 44).</summary>
        public static readonly Rect Box = new Rect(274, 16, 520, 462);
        public const float W = 520, H = 462;

        /// <summary>Hàng tab <c>sqfn</c>: ô cao 32, padRight 2, giữa hàng cao 36; rộng 116 như các bảng khác (bề rộng tối thiểu của ảnh
        /// <c>btn-tab</c> chưa REA) [Đo ảnh dt-15: x 143, bước 118, y 45].</summary>
        public const float TabY = 46, TabW = 116, TabH = 32, TabGap = 2;
        public static float TabX(int count) => (W - (count * TabW + (count - 1) * TabGap)) / 2;

        /// <summary>Hàng đầu (<c>sqcx</c> trong bảng rộng 472, padTop 2): icon 24 padRight 8, chữ rộng 440.</summary>
        public const float HeadX = 24, HeadY = 82, IconSize = 24, HeadTextX = 56, HeadTextW = 440;
        public const string FundIcon = "ui/sq_icon_fund", MeritIcon = "ui/sq_icon_merit";

        /// <summary>Thẻ Binh pháp (<c>sqcp</c>).</summary>
        public static class Tactics
        {
            public const float HeadH = 26;
            /// <summary>Dòng cảnh báo 472 × 18, luôn giữ chỗ, chỉ có chữ khi sứ quân thiếu lương.</summary>
            public static readonly Rect Warning = new Rect(24, 108, 472, 18);
            /// <summary>Danh sách <c>sqcb</c> 480 × 298 (nền <c>panel_list</c>).</summary>
            public static readonly Rect List = new Rect(20, 126, 480, 298);
            /// <summary>Vùng cuộn: nền danh sách trừ lề 14 trên, dưới [Đo ảnh dt-15: thẻ đầu ở y 146 của khung, thẻ cuối bị cắt 14
            /// trên mép dưới nền].</summary>
            public static readonly Rect Rows = new Rect(20, 140, 480, 270);
            /// <summary>Hàng cao 58, padBottom 6, padLeft/Right 16; danh sách padTop/Bottom 6.</summary>
            public const int RowTop = 6, RowStep = 64, ContentPad = 12, MinContentH = 270;
            public const float RowX = 16, RowW = 448, RowH = 58;
            /// <summary>Nền hàng pad (4, 10, 4, 10); icon <c>sq_tech_&lt;mã&gt;</c> 40 × 40 padRight 10.</summary>
            public const float IconX = 10, IconY = 9, Icon = 40;
            public const string IconPrefix = "ui/sq_tech_";
            /// <summary>Ô chữ rộng 448 − 70 (378), có nút thì trừ 120; cao 50; hai dòng chelthm16 cao 20, regular14 cao 17 căn giữa dọc.</summary>
            public const float TextX = 60, TextY = 4, TextH = 50, TextW = 378, ButtonCell = 120, Line1H = 20, Line2H = 17;
            /// <summary>Nút "Nghiên cứu" 116 × 34 <c>blue-bd-2-16</c>, sát lề phải của nền.</summary>
            public static readonly Rect Button = new Rect(322, 12, 116, 34);
            /// <summary>"Đang tải..." khi chưa có danh sách (vị trí chưa REA: giữa vùng cuộn 270, như thẻ Quân nhu) [project đặt].</summary>
            public static readonly Rect Empty = new Rect(0, 124, 480, 22);
        }

        /// <summary>Thẻ Quân nhu (<c>sqcf</c>).</summary>
        public static class Supplies
        {
            public const float HeadH = 30;
            /// <summary>Danh sách 480 × 286, padTop 2.</summary>
            public static readonly Rect List = new Rect(20, 114, 480, 286);
            /// <summary>Vùng cuộn: nền trừ lề 14 trên, dưới như thẻ Binh pháp.</summary>
            public static readonly Rect Rows = new Rect(20, 128, 480, 258);
            /// <summary>Hàng cao 62 [Đo ảnh dt-17: bước 68, thẻ đầu ở y 133].</summary>
            public const int RowTop = 6, RowStep = 68, ContentPad = 12, MinContentH = 258;
            public const float RowX = 16, RowW = 448, RowH = 62;
            /// <summary>Ô vật phẩm 48 × 48 padRight 10; chưa mở thì nhân màu 0,45.</summary>
            public const float IconX = 10, IconY = 7, Icon = 48, Dim = 0.45f;
            /// <summary>Ô chữ rộng d − 210 (270), cao 54, ba dòng 20 / 17 / 17.</summary>
            public const float TextX = 68, TextY = 4, TextW = 270, Line1H = 20, Line2H = 17;
            /// <summary>Nút "Mua" 96 × 34 <c>btn-yellow-bd-16</c>.</summary>
            public static readonly Rect Button = new Rect(342, 14, 96, 34);
            /// <summary>Chân <c>sqcx(1, 480)</c> cao 20, padTop 4.</summary>
            public static readonly Rect Footer = new Rect(20, 404, 480, 20);
            /// <summary>"Quân nhu chưa có mục nào." (vị trí chưa REA: giữa vùng cuộn) [project đặt].</summary>
            public static readonly Rect Empty = new Rect(0, 118, 480, 22);
        }

        public const float ButtonFont = 16;
        /// <summary>Nút khoá: nhân màu ảnh nút (ảnh khoá của <c>blue-bd-2-16</c>, <c>btn-yellow-bd-16</c> chưa REA) [project đặt].</summary>
        public const float DisabledTint = 0.6f;

        /// <summary>Hộp chi tiết Binh pháp (<c>sqco</c>): ScrollPane 400 × min(300, chữ + 48), nền <c>panel_list</c> lề 14, ô chữ pad 10
        /// rộng 352; khung 440 × (cao + 84).</summary>
        public static class Detail
        {
            public const float PaneW = 400, MaxH = 300, BackPad = 14, TextPad = 10, TextW = 352;
            public const float Line16 = 20, Line14 = 17;
        }
    }
}
