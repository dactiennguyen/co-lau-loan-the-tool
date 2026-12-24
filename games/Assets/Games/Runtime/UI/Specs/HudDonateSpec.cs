using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>Cửa sổ Nạp Kim trong game (docs/app/hud-windows.md#nút-nạp-kim) [project đặt: game gốc không có]. Đơn vị sân khấu.</summary>
    public static class HudDonateSpec
    {
        public const int ChipColumns = 3;
        /// <summary>Thẻ mức tiền: số tiền ở nửa trên, số Kim và icon Kim ở nửa dưới (<see cref="ChipKimSize"/>).</summary>
        public const float ChipH = 46, ChipStep = 52, ChipGap = 8, ChipKimSize = 13;
        /// <summary>Icon Kim (<see cref="HudCommonSpec.Gold"/>, ảnh vuông, viên Kim chiếm 96 % ngang) đứng sau số: cạnh = cỡ chữ × <see cref="KimIcon"/>,
        /// cách chữ cỡ chữ × <see cref="KimIconGap"/>.</summary>
        public const float KimIcon = 1.3f, KimIconGap = 0.15f;
        /// <summary>Nhãn đỏ "+N%" ở góc trên phải thẻ có thưởng (bậc hay đợt khuyến mại): nhô lên khỏi thẻ <see cref="TagRise"/>.</summary>
        public const float TagH = 16, TagPadX = 5, TagRise = 7, TagInset = 3, TagSize = 11;
        public const float TitleSize = 16, TextSize = 14, HintSize = 13, AmountSize = 20;
        public const float TitleH = 20, FieldH = 32, LineH = 18;
        /// <summary>Khoảng từ đầu khối chọn tiền tới: hàng mức đầu tiên, rồi (tính từ sau hàng mức cuối) ô nhập, dòng mức tối thiểu, cuối khối.</summary>
        public const float ChipsTop = 28, FieldTop = 0, RuleTop = 36, PickTail = 60;
        public const int FieldMax = 13;

        /// <summary>Lời trên cùng (cách nạp, tỉ lệ hay đợt khuyến mại): cao của thẻ theo số dòng, khoảng tới phần dưới.</summary>
        public const float NotePad = 10, NoteLineH = 17, NoteGap = 8;
        public static readonly Color NoteBack = new Color32(255, 239, 190, 255);

        /// <summary>Phần bề ngang chữ của lời được lấp khi xếp bậc thưởng và đếm dòng ngắt: chữ đo bằng tổng bề rộng từng chữ, chừa
        /// một ít để dòng vừa khít không bị Unity ngắt thành hai.</summary>
        public const float NoteFill = 0.96f;

        /// <summary>Cao theo số dòng khi vẽ của lời (đã tính dòng dài bị ngắt; ít nhất hai).</summary>
        public static float NoteH(int lines) => NotePad + NoteLineH * Mathf.Max(2, lines);

        /// <summary>Bảng thông tin chuyển khoản: bốn dòng nhãn, giá trị, nút Chép. Ngang: dòng giãn ra cho kín tới đáy cửa sổ.</summary>
        public const float RowH = 31, RowsPad = 6, RowPadX = 10, LabelW = 92, CopyW = 58, CopyH = 26;
        public const int Rows = 4;
        public const float RowsH = Rows * RowH + 2 * RowsPad;

        /// <summary>Thẻ trắng chứa mã QR; quanh mã chừa đúng 4 ô trắng của chuẩn (nằm trong ảnh mã).</summary>
        public const float QrCard = 216, QrPad = 8;
        public const int QrQuiet = 4;
        /// <summary>Dưới mã: số tiền, rồi dòng "Nhận N Kim" cao <see cref="KimH"/>.</summary>
        public const float AmountH = 28, KimH = 20, KimSize = 15, HintGap = 6;
        /// <summary>Nút Lưu ảnh QR dưới số tiền; ảnh lưu mỗi ô <see cref="SavePixels"/> điểm (mã cỡ 7 là 636 điểm).</summary>
        public const float SaveW = 130, SaveH = 30, SaveGap = 2;
        public const int SavePixels = 12;

        public static class Landscape
        {
            /// <summary>Cao tối thiểu: cột mã QR (mã, số tiền, dòng Kim, nút Lưu, lời nhắc ba dòng) vừa đủ.</summary>
            public const float W = 650, MinH = 484, GapX = 24;
            public const float RightW = 226;
            public const float LeftW = W - 2 * HudPortraitDialogSpec.PadX - GapX - RightW;
            public const float RightX = HudPortraitDialogSpec.PadX + LeftW + GapX;

            /// <summary>Chừa trên và dưới cửa sổ khi thu cho vừa sân khấu: đúng phần bảng tên nhô lên khỏi khung (<see cref="HudFrameSpec.Dialog.PlateTop"/>).</summary>
            public const float FitMargin = -HudFrameSpec.Dialog.PlateTop;

            /// <summary>Hệ số thu cửa sổ cao <paramref name="h"/> cho vừa sân khấu ngang 500; vừa rồi thì 1. Cửa sổ cao hơn khi nhiều mức gợi ý
            /// hay lời dài (12 mức và lời 3 dòng cao 565; 2 mức và lời 3 dòng 501, thu chừng 2 %). Thu quanh góc trên-trái của khung.</summary>
            public static float FitScale(float h) => Mathf.Min(1, (HudStageSpec.Height - 2 * FitMargin) / h);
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

        /// <summary>Cao của cửa sổ theo số mức gợi ý (tối đa 12) và số dòng của lời trên cùng: ngang lấy cột trái, không thấp hơn cột mã QR
        /// (lời dài thì cột mã cũng dời xuống); dọc xếp chồng.</summary>
        public static float BoxH(int presets, bool portrait, int noteLines)
        {
            float note = NoteH(noteLines), pads = HudPortraitDialogSpec.PadTop + note + NoteGap + HudPortraitDialogSpec.PadBottom;
            return portrait
                ? pads + PickH(presets) + QrCard + AmountH + KimH + SaveGap + SaveH + Portrait.Gap + RowsH + Portrait.Gap + Portrait.HintH
                : Mathf.Max(Landscape.MinH + note - NoteH(2), pads + PickH(presets) + RowsH);
        }
    }
}
