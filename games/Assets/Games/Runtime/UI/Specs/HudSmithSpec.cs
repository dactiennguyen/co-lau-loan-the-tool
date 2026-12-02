using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Cửa sổ Pháp sư <c>com.g.e.sqjf</c> / <c>sqad</c> (1.1.2), toạ độ stage y xuống tính từ góc trên-trái khung
    /// (captures/evidence-smith-0212/README.md, bảng vị trí).
    /// </summary>
    public static class HudSmithSpec
    {
        /// <summary>Khung <c>c</c>: 668 × 390 = 20 + 628 + 20 × 44 + 280 + (6 + 40) + 20, giữa stage: (⌊(1068 − 668)/2⌋, 52).</summary>
        public static readonly Rect Box = new Rect(200, 52, 668, 390);

        /// <summary>Hàng tiêu đề <c>padTop(−44)</c> (không phải −58 như <c>sqba</c>): tấm 240 × 40 đỉnh ở 2.</summary>
        public const float PlateTop = 2;

        public static readonly Rect Close = new Rect(632, 0, 36, 36);

        /// <summary>Tab <c>sqfj</c> 116 × 32, bảng tab giữa vùng 628: (628 − 236)/2 + 20 = 216.</summary>
        public static readonly Rect Tab0 = new Rect(216, 44, 116, 32), Tab1 = new Rect(334, 44, 116, 32);

        /// <summary>Stack chứa nội dung tab (<c>sqbm</c> / <c>sqj</c> / <c>sqbs</c>) 628 × 248.</summary>
        public static readonly Rect Stack = new Rect(20, 76, 628, 248);

        /// <summary>Nút <c>blue-bd-2-16</c> <c>size(110, 40).padTop(6).right()</c>.</summary>
        public static readonly Rect Start = new Rect(538, 330, 110, 40);
        public const string StartUp = "ui/x1/btn_blue", StartDown = "ui/x1/btn_blue_pressed", StartDisabled = "ui/x1/btn_blue_disabled";
        public static readonly Vector4 StartSlice = new Vector4(14, 14, 14, 14);
        public const float StartFont = 16;

        /// <summary>Nền mờ toàn màn <c>com.d.sqk.aA</c> = <c>ui/dim_overlay</c> lề 4, vẽ trước khung (<c>sqjf.draw</c>).</summary>
        public const string Dim = "ui/x1/dim_overlay";
        public static readonly Vector4 DimSlice = new Vector4(4, 4, 4, 4);

        /// <summary>Dải tiền <c>com.g.t.sqdn</c>: ô 160 × 32 cách 170 từ x 20, đáy ô ở y-up 77 (y xuống 339).</summary>
        public static class Money
        {
            public const float X = 20, Y = 339, W = 160, H = 32, Step = 170;
            public const float IconX = 6, IconGap = 3;
            public static readonly Vector2 XuIcon = new Vector2(21, 20), XuLockIcon = new Vector2(24, 20), GoldIcon = new Vector2(29, 18);
            /// <summary>regular16 (<c>sqey.I</c>) BLACK. Đỉnh dòng = 16 + <c>sqey.I.b()</c> (OPEN): chữ đặt giữa ô.</summary>
            public const float ValueSize = 16;
        }

        /// <summary>Tab Nâng cấp <c>sqbm</c> (toạ độ trong Stack).</summary>
        public static class Upgrade
        {
            public const float Slot = 48;
            public static readonly Vector2 Left = new Vector2(79, 0), LeftAlone = new Vector2(141, 0), Right = new Vector2(203, 0);
            /// <summary>Mũi tên <c>sqbq</c>: <c>pointer_arrow</c> 11 khung, khung = (sqfr.c / 2) mod 11, vẽ 28 × 28.</summary>
            public static readonly Rect Arrow = new Rect(151, 10, 28, 28);
            public const string ArrowSheet = "unclassified/pointer_arrow";
            public const int ArrowFrames = 11, ArrowTicksPerFrame = 2;
            /// <summary>ScrollPane "inventory-detail" (nền <c>panel_list</c> lề 14) của lưới đá.</summary>
            public static readonly Rect Grid = new Rect(0, 53, 330, 195);
            public static readonly Rect Text = new Rect(335, 0, 293, 248);
        }

        /// <summary>Tab Kết hợp <c>sqj</c> (toạ độ trong Stack): lưới style "inventory" 330 × 248, chữ như Nâng cấp.</summary>
        public static class Fuse
        {
            public static readonly Rect Grid = new Rect(0, 0, 330, 248);
            public static readonly Rect Text = new Rect(335, 0, 293, 248);
        }

        /// <summary>Lưới đá <c>com.g.t.sqfs</c>: 6 cột = (330 − 2·10)/(48 + 2), ô 48 bước 50, ô (c, r) ở (16 + 50c, 17 + 50r) trong ScrollPane.</summary>
        public static class Cells
        {
            public const int Columns = 6;
            public const float Size = 48, Step = 50, Left = 16, Top = 17;
        }

        /// <summary>
        /// Bảng chữ <c>com.g.t.sqfu(293)</c>: rộng chữ 265, regular14 (<c>sqey.y</c>) BLACK, dòng đầu cách đỉnh ScrollPane 18,
        /// lề trái 14 (nền <c>panel_list</c> lề 14).
        /// </summary>
        public static class TextPanel
        {
            public const float Inset = 14, Top = 18, Width = 265, Size = 14;
        }

        /// <summary>
        /// Tab Hành trang <c>sqbs(0)</c>: <c>sqck</c> trong ScrollPane 628 × 248 (<c>sqbs.k3</c> 0x316aeb0). 12 cột, ô 48 bước 50; lề trong
        /// lấy như lưới túi của Bản thân (<c>sqck</c>, docs/app/hud-windows.md#lưới-túi-sqck): nền lề 14, lưới giữa vùng, ô cách đỉnh 2.
        /// </summary>
        public static class Bag
        {
            public const int Columns = 12;
            public const float Inset = 14, Size = 48, Step = 50, Top = 2;
        }

        /// <summary>Hiệu ứng lên cấp <c>sqbl</c>: 0,48 s, phóng 1 + (đổi bậc ? 0,40 : 0,25)·c, alpha 1 − c, hai lớp khi đổi bậc.</summary>
        public static class Flash
        {
            public const float Seconds = 0.48f, Grow = 0.25f, GrowTier = 0.40f;
        }

        /// <summary>
        /// Hộp số lượng của "Chọn nhiều" (<c>com.g.e.sqhz</c>, nút OK đổi "Mua" → "Đặt"). Vị trí, cỡ chưa đọc (OPEN): khung và
        /// nút theo hộp hỏi <c>sqam</c> của bản làm lại.
        /// </summary>
        public static class Quantity
        {
            public const float W = 420, H = 190, LabelTop = 22, LabelH = 24, FieldTop = 66, FieldW = 120, FieldH = 40, StepW = 40, Gap = 8;
            public const float ButtonTop = 128, ButtonW = 110, ButtonH = 40, ButtonGap = 30, Font = 16;
        }
    }
}
