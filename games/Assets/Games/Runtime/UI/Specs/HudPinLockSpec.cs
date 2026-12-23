using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Khoá đồ bằng mã 4 số [project đặt, game gốc không có] (docs/app/hud-windows.md#khoá-đồ): nút cạnh nút Sắp xếp của Hành trang, Kho đồ,
    /// và hộp nhập mã. Toạ độ theo đơn vị sân khấu.
    /// </summary>
    public static class HudPinLockSpec
    {
        public const string LockArt = "unclassified/lock", OpenArt = "ui/lock_open", MailArt = "ui/x1/icon_mail_closed";
        /// <summary>Hai hình ổ khoá cùng thân 52 điểm; càng khoá của hình mở cao hơn nên vẽ neo theo đáy.</summary>
        const float LockRatio = 63f / 52, OpenRatio = 72f / 52;

        /// <summary>Chỗ vẽ ổ khoá rộng <paramref name="w"/>, đáy ở <paramref name="bottom"/>.</summary>
        public static Rect Padlock(bool open, float x, float bottom, float w)
        {
            float h = w * (open ? OpenRatio : LockRatio);
            return new Rect(x, bottom - h, w, h);
        }

        /// <summary>Nút trong hàng Sắp xếp: ổ khoá và chữ.</summary>
        public static class Row
        {
            public const float W = 124, Gap = 8, IconX = 13, IconW = 20, IconLift = 10, LabelX = 34, LabelRight = 6;

            /// <summary>Ngay trước nút Sắp xếp ở <paramref name="sort"/>.</summary>
            public static Rect Button(Rect sort) => new Rect(sort.x - Gap - W, sort.y, W, sort.height);
        }

        public const float ContentW = 444, ContentH = 226;
        public const float W = ContentW + HudPortraitDialogSpec.PadX * 2, H = HudPortraitDialogSpec.PadTop + ContentH + HudPortraitDialogSpec.PadBottom;
        /// <summary>Nền sau hộp tối đi để hộp không lẫn vào cửa sổ bên dưới.</summary>
        public static readonly Color Dim = new Color(0, 0, 0, 0.55f);
        public const string BackArt = "ui/x1/icon_prev", NextArt = "ui/x1/icon_next";
        public static readonly Rect Back = new Rect(0, 0, 32, 32);

        // Nhập mã: cột trái là hình, câu hỏi, ô số, câu trả lời, nút dưới; cột phải là bàn phím số.
        const float LeftW = 240;
        public const float IconW = 34, IconX = (LeftW - IconW) / 2, IconBottom = 47;
        public static readonly Rect MailIcon = new Rect((LeftW - 46) / 2, 2, 46, 46);
        public static readonly Rect Prompt = new Rect(0, 51, LeftW, 40);
        public static readonly Rect Message = new Rect(0, 145, LeftW, 46);
        public static readonly Rect Bottom = new Rect((LeftW - 132) / 2, 193, 132, 33);
        public const float PromptSize = 16, MessageSize = 13, ButtonSize = 15;

        const float CellY = 95, CellH = 46, PinW = 46, PinGap = 10, CodeW = 35, CodeGap = 6;
        public const float DigitSize = 24;
        /// <summary>Số vừa gõ hiện chừng này giây rồi thành dấu che.</summary>
        public const float ShowSeconds = 0.7f;
        /// <summary>Nền ô sẽ nhận số kế tiếp.</summary>
        public static readonly Color ActiveCell = new Color(0.72f, 0.88f, 1f);

        public static Rect Cell(int i, int digits)
        {
            (float w, float gap) = digits > 4 ? (CodeW, CodeGap) : (PinW, PinGap);
            float row = digits * w + (digits - 1) * gap;
            return new Rect((LeftW - row) / 2 + i * (w + gap), CellY, w, CellH);
        }

        /// <summary>Bàn phím số 3 × 4: 1–9, hàng cuối 0 ở giữa và Xoá bên phải.</summary>
        public static class Pad
        {
            public static readonly Rect Panel = new Rect(LeftW + 16, 0, ContentW - LeftW - 16, ContentH);
            const float PadX = 10, PadY = 12, Gap = 6, KeyW = 52, KeyH = 46;
            public const float DigitSize = 22, EraseSize = 15;
            public const int ZeroCell = 10, EraseCell = 11;

            public static Rect Key(int cell) => new Rect(PadX + cell % 3 * (KeyW + Gap), PadY + cell / 3 * (KeyH + Gap), KeyW, KeyH);
        }

        /// <summary>Đồ đang mở: thẻ trạng thái có nút Khoá ngay, rồi ba dòng chọn.</summary>
        public static class Manage
        {
            public static readonly Rect Status = new Rect(0, 0, ContentW, 74);
            public const float IconX = 16, IconW = 32, IconBottom = 60;
            public static readonly Rect Title = new Rect(62, 14, 236, 24), Left = new Rect(62, 38, 236, 20), LockNow = new Rect(306, 16, 124, 42);
            public const float TitleSize = 17, LeftSize = 14;
            const float RowsY = 82, RowH = 43, RowGap = 7.5f;
            public static readonly Rect Label = new Rect(16, 0, 220, RowH), Value = new Rect(236, 0, 162, RowH), Next = new Rect(408, 8.5f, 26, 26);
            public const float LabelSize = 16, ValueSize = 15;

            public static Rect Row(int i) => new Rect(0, RowsY + i * (RowH + RowGap), ContentW, RowH);
        }

        /// <summary>Các mức giờ tự khoá, ba ô một hàng.</summary>
        public static class Auto
        {
            public static readonly Rect Prompt = new Rect(36, 0, ContentW - 72, 32);
            public const float Size = 16;

            public static readonly Rect Panel = new Rect(0, 40, ContentW, ContentH - 40);
            public static Rect Choice(int i) => new Rect(10 + i % 3 * 144, 10 + i / 3 * 57, 136, 52);
        }
    }
}
