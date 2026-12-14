using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>Cửa sổ Donate trong game (docs/app/hud-windows.md#nút-donate) [project đặt: game gốc không có]. Đơn vị sân khấu.</summary>
    public static class HudDonateSpec
    {
        public const int ChipColumns = 3;
        public const float ChipH = 34, ChipStep = 40, ChipGap = 8;
        public const float TitleSize = 16, TextSize = 14, HintSize = 13, AmountSize = 20;
        public const float TitleH = 20, FieldH = 32, LineH = 18;
        /// <summary>Khoảng từ đầu khối chọn tiền tới: hàng mức đầu tiên, rồi (tính từ sau hàng mức cuối) ô nhập, dòng mức tối thiểu, cuối khối.</summary>
        public const float ChipsTop = 24, FieldTop = 0, RuleTop = 36, PickTail = 60;
        public const int FieldMax = 13;

        /// <summary>Lời trên cùng (tự nguyện, cảm ơn, tiền dùng để phát triển game): cao của thẻ theo số dòng, khoảng tới phần dưới.</summary>
        public const float NotePad = 10, NoteLineH = 17, NoteGap = 8;
        public static readonly Color NoteBack = new Color32(255, 239, 190, 255);

        /// <summary>Ngang hai dòng, dọc ba dòng.</summary>
        public static float NoteH(bool portrait) => NotePad + NoteLineH * (portrait ? 3 : 2);

        /// <summary>Bảng thông tin chuyển khoản: bốn dòng nhãn, giá trị, nút Chép. Ngang: dòng giãn ra cho kín tới đáy cửa sổ.</summary>
        public const float RowH = 31, RowsPad = 6, RowPadX = 10, LabelW = 92, CopyW = 58, CopyH = 26;
        public const int Rows = 4;
        public const float RowsH = Rows * RowH + 2 * RowsPad;

        /// <summary>Thẻ trắng chứa mã QR; quanh mã chừa đúng 4 ô trắng của chuẩn (nằm trong ảnh mã).</summary>
        public const float QrCard = 216, QrPad = 8;
        public const int QrQuiet = 4;
        public const float AmountH = 28, HintGap = 6;
        /// <summary>Nút Lưu ảnh QR dưới số tiền; ảnh lưu mỗi ô <see cref="SavePixels"/> điểm (mã cỡ 7 là 636 điểm).</summary>
        public const float SaveW = 130, SaveH = 30, SaveGap = 2;
        public const int SavePixels = 12;

        public static class Landscape
        {
            public const float W = 650, MinH = 464, GapX = 24;
            public const float RightW = 226;
            public const float LeftW = W - 2 * HudPortraitDialogSpec.PadX - GapX - RightW;
            public const float RightX = HudPortraitDialogSpec.PadX + LeftW + GapX;
        }

        public static class Portrait
        {
            public const float W = 460, ContentW = W - 2 * HudPortraitDialogSpec.PadX, HintH = 38, Gap = 8;
        }

        public static int ChipRows(int presets) => (presets + ChipColumns - 1) / ChipColumns;

        /// <summary>Cao của khối chọn số tiền (tên khối, các mức, ô nhập, dòng mức tối thiểu).</summary>
        public static float PickH(int presets) => ChipsTop + ChipRows(presets) * ChipStep + PickTail;

        public static Rect Chip(int i, float width)
        {
            float w = (width - (ChipColumns - 1) * ChipGap) / ChipColumns;
            return new Rect(i % ChipColumns * (w + ChipGap), ChipsTop + i / ChipColumns * ChipStep, w, ChipH);
        }

        /// <summary>Cao của cửa sổ theo số mức gợi ý (tối đa 12): ngang lấy cột trái, không thấp hơn cột mã QR; dọc xếp chồng.</summary>
        public static float BoxH(int presets, bool portrait)
        {
            float pads = HudPortraitDialogSpec.PadTop + NoteH(portrait) + NoteGap + HudPortraitDialogSpec.PadBottom;
            return portrait
                ? pads + PickH(presets) + QrCard + AmountH + SaveGap + SaveH + Portrait.Gap + RowsH + Portrait.Gap + Portrait.HintH
                : Mathf.Max(Landscape.MinH, pads + PickH(presets) + RowsH);
        }
    }
}
