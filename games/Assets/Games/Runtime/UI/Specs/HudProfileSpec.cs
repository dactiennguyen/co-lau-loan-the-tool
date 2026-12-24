using UnityEngine;

namespace Games.UI.Specs
{
    // games/README.md#đổi-tên-ngoại-hình: Đổi tên (com.g.r.sqm) và Ngoại hình (com.g.r.sqa) của game gốc 1.2.1. Số trong jadx và trong
    // code máy: khung Đổi tên rộng 420, nội dung 364, ô nhập 364 × 40, nút 120 × 40 cách 12; Ngoại hình: hình 170 × 200, nhãn hàng
    // 100 × 36, cột lựa chọn 260 (ngang) hay 300 (dọc), ô màu 36 cách 8 (squ.draw 0x369e9cc), dòng tiền chữ 16 với icon ở mép phải
    // (sqj.draw 0x3675528). Vị trí dọc của từng dòng, tấm nền quanh hai dòng tiền và cỡ hình xem trước là project đặt. Đơn vị sân khấu.
    public static class HudProfileSpec
    {
        /// <summary>Nhãn và tên đang dùng (kiểu "default" chelthm14), ghi chú (lb-regular-14), chữ nút (btn-yellow-bd-16).</summary>
        public const float LabelSize = 14, NoteSize = 14, ButtonSize = 16;
        public const float ButtonW = 120, ButtonH = 40, ButtonGap = 12, BottomPad = 18;

        /// <summary>Hai nút giữa khung rộng <paramref name="w"/>, đỉnh <paramref name="y"/>: trái (Đổi tên / Mặc định), phải (Hủy / Lưu).</summary>
        public static Rect LeftButton(float w, float y) => new Rect((w - 2 * ButtonW - ButtonGap) / 2, y, ButtonW, ButtonH);

        public static Rect RightButton(float w, float y) => new Rect((w + ButtonGap) / 2, y, ButtonW, ButtonH);

        public static Rect Box(float w, float h, (int w, int h) stage, bool portrait) =>
            portrait ? HudPortraitDialogSpec.Box(w, h, stage.w, stage.h) : new Rect((HudStageSpec.Width - w) / 2, (HudStageSpec.Height - h) / 2, w, h);

        /// <summary>
        /// Hai dòng tiền "Giá" và "Đang có" (<c>sqj</c>): nhãn bên trái, số căn phải cách icon <see cref="IconGap"/>, icon loại tiền ở mép phải
        /// (chữ regular16). Tấm nền quanh hai dòng là project đặt.
        /// </summary>
        public static class Money
        {
            public const float TextSize = 16, IconGap = 4;
            public const float H = 58, PadX = 12, PadY = 5, LineH = 24;

            public static Rect Line(float panelW, int i) => new Rect(PadX, PadY + i * LineH, panelW - 2 * PadX, LineH);
        }

        /// <summary>Đổi tên: ngang và dọc cùng một khung.</summary>
        public static class Rename
        {
            public const float W = 420, ContentW = 364, X = (W - ContentW) / 2;
            public const float FieldSize = 18;
            public static readonly Rect Current = new Rect(X, 50, ContentW, 22);
            public static readonly Rect Field = new Rect(X, 78, ContentW, 40);
            public static readonly Rect Rule = new Rect(X, 124, ContentW, 38);
            public static readonly Rect MoneyBox = new Rect(X, 168, ContentW, Money.H);
            public static readonly Rect Status = new Rect(X, 230, ContentW, 36);
            public const float ButtonY = 270, H = ButtonY + ButtonH + BottomPad;
        }

        /// <summary>Ngoại hình: ngang hình bên trái, bốn hàng bên phải; dọc hình ở trên (như <c>sqa</c> khi <c>sqo.g</c>).</summary>
        public static class Look
        {
            public static readonly Vector2 PreviewSize = new Vector2(170, 200);
            /// <summary>Hình xem trước phóng so với gốc (gốc vẽ nhân vật cỡ bản đồ trên bệ 96 × 32) để thấy rõ tóc và mặt.</summary>
            public const float PreviewZoom = 1.3f;
            /// <summary>Tỉ lệ vẽ nhân vật: cỡ bản đồ 0,5 nhân <see cref="PreviewZoom"/>.</summary>
            public const float CharacterScale = 0.5f * PreviewZoom;
            /// <summary>Bệ đá <c>stone</c> dưới chân (<c>sqf.draw</c> 0x363897c: bệ 96 × 32 giữa ô, chân nhân vật dưới đỉnh bệ 5).</summary>
            public const string Pedestal = "unclassified/stone";
            public static readonly Vector2 PedestalSize = new Vector2(96, 32) * PreviewZoom;
            public const float PedestalBottomPad = 20, FeetBelowPedestalTop = 5 * PreviewZoom;
            /// <summary>Hình (cánh, vũ khí dài) bị cắt ở trong viền tấm nền chừng này, không đè lên viền.</summary>
            public const float ClipInset = 3;

            /// <summary>Bệ trong ô hình: giữa theo chiều ngang; ô cao hơn <see cref="PreviewSize"/> thì hình đứng giữa phần cao thêm.</summary>
            public static Rect PedestalIn(Rect preview) => new Rect(preview.x + (preview.width - PedestalSize.x) / 2,
                preview.yMax - PedestalBottomPad - (preview.height - PreviewSize.y) / 2 - PedestalSize.y, PedestalSize.x, PedestalSize.y);

            /// <summary>Điểm chân nhân vật trong khung.</summary>
            public static Vector2 FeetIn(Rect preview) => new Vector2(preview.x + preview.width / 2, PedestalIn(preview).y + FeetBelowPedestalTop);

            public const float RowH = 36, LabelW = 100, NameSize = 13, NameY = 20, NameH = 18;
            /// <summary>Khoảng trên của hàng: hàng mũi tên thứ hai cách 6; nhãn hàng màu cách 10, dãy ô màu cách 4.</summary>
            public const float SelectorGap = 6, SwatchLabelGap = 10, SwatchGap = 4;
            public static readonly Vector2 Arrow = new Vector2(28, 28);
            public const float ArrowInset = 16, ArrowSeconds = 0.08f;
            public const string ArrowSheet = "unclassified/pointer_arrow";
            public const float Top = 50, MoneyGap = 10, StatusGap = 4, StatusH = 22, ButtonGapY = 4;

            /// <summary>
            /// Dãy ô màu của Màu tóc và Màu da (<c>squ</c>): ô 36 cách 8, số cột theo bề rộng (<c>squ.a()</c> 0x3699c34). Vẽ theo nhánh không có
            /// ảnh của gốc: vành nâu ⌀34 màu (0,17; 0,06; 0), lòng ⌀28 tô màu lựa chọn, ô đang chọn thêm vành vàng ⌀42 màu (1; 0,85; 0,3).
            /// </summary>
            public static class Swatch
            {
                public const float Cell = 36, Gap = 8, Pitch = Cell + Gap, Inset = Gap / 2;
                public const float Fill = 28, Ring = 34, Selected = 42;
                public const uint RingInk = 0x2B0F00, SelectedInk = 0xFFD94D;

                public static int Columns(float width) => Mathf.Max(1, (int)((width + Gap) / Pitch));

                public static int RowCount(int count, int columns) => Mathf.Max(1, (count + columns - 1) / columns);

                public static float Height(int count, float width) => RowCount(count, Columns(width)) * Pitch;

                /// <summary>Tâm ô thứ <paramref name="i"/> trong dãy <paramref name="columns"/> cột.</summary>
                public static Vector2 Center(int i, int columns) =>
                    new Vector2(Inset + i % columns * Pitch + Cell / 2, Inset + i / columns * Pitch + Cell / 2);

                /// <summary>Bề rộng dãy <paramref name="count"/> ô xếp một dòng (dãy cuộn ngang của màn Tạo nhân vật).</summary>
                public static float StripWidth(int count) => count * Pitch;

                /// <summary>
                /// Dãy một dòng đang cuộn <paramref name="scrolled"/> trong khung rộng <paramref name="view"/>: chỗ cuộn mới để ô
                /// <paramref name="index"/> nằm trọn trong khung, cuộn ít nhất có thể; ô đang thấy trọn thì giữ nguyên.
                /// </summary>
                public static float StripScroll(int index, int count, float view, float scrolled)
                {
                    float left = index * Pitch, right = left + Pitch, to = scrolled;
                    if (left < scrolled) to = left;
                    else if (right > scrolled + view) to = right - view;
                    return Mathf.Clamp(to, 0, Mathf.Max(0, StripWidth(count) - view));
                }
            }

            /// <summary>Bố cục của một lần mở: chiều cao theo số màu tóc và màu da của bộ lựa chọn.</summary>
            public readonly struct Plan
            {
                public readonly float W, H, RowsX, RowsW, ButtonY;
                public readonly Rect Preview, HairRow, HairColors, FaceRow, SkinColors, MoneyBox, Status;

                public Plan(bool portrait, int hairColors, int skinColors)
                {
                    float pad = portrait ? 20 : 24;
                    W = portrait ? 440 : 590;
                    float content = W - 2 * pad;
                    Rect preview = portrait ? new Rect((W - PreviewSize.x) / 2, Top, PreviewSize.x, PreviewSize.y) : new Rect(pad, Top, PreviewSize.x, PreviewSize.y);
                    RowsX = portrait ? pad : pad + PreviewSize.x + 12;
                    RowsW = portrait ? content : content - PreviewSize.x - 12;
                    float swatchW = RowsW - LabelW;
                    float y = portrait ? preview.yMax + 8 : Top;
                    HairRow = new Rect(RowsX, y, RowsW, RowH);
                    y += RowH + SwatchGap;
                    HairColors = new Rect(RowsX, y, RowsW, Swatch.Height(hairColors, swatchW));
                    y = HairColors.yMax + SelectorGap;
                    FaceRow = new Rect(RowsX, y, RowsW, RowH);
                    y += RowH + SwatchGap;
                    SkinColors = new Rect(RowsX, y, RowsW, Swatch.Height(skinColors, swatchW));
                    // Ngang: ô hình cao bằng cả cột hàng bên phải, không để trống dưới hình.
                    if (!portrait) preview.height = Mathf.Max(preview.height, SkinColors.yMax - Top);
                    Preview = preview;
                    y = Mathf.Max(SkinColors.yMax, Preview.yMax) + MoneyGap;
                    MoneyBox = new Rect(pad, y, content, Money.H);
                    Status = new Rect(pad, MoneyBox.yMax + StatusGap, content, StatusH);
                    ButtonY = Status.yMax + ButtonGapY;
                    H = ButtonY + ButtonH + BottomPad;
                }
            }
        }
    }
}
