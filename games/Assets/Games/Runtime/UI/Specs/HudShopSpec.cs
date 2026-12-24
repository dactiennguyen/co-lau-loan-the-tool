using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Cửa sổ cửa hàng NPC <c>com.g.e.sqhr</c> (1.1.2; 1.2.0 <c>com.g.e.sqhw</c>), đo bằng giả lập JNI của <c>sqhr.a1</c>, <c>draw</c>,
    /// <c>com.g.e.sqat.a8</c>, <c>com.g.t.sqdn</c>, <c>com.g.a.sql</c>, <c>com.g.e.sqhz</c> và đối chiếu ảnh máy
    /// captures/phone-0212/shop4.png, shop5.png, batu-shop-bought.png (captures/evidence-shop-0212/README.md). Đơn vị sân
    /// khấu, trục y xuống; toạ độ trong khung tính từ góc trên trái của khung.
    /// </summary>
    public static class HudShopSpec
    {
        /// <summary>Ô lưới <c>ScrollPane "inventory"</c>: rộng <c>(int)(0.8·W) − 250</c> (W = rộng sân khấu), cao 300.</summary>
        public static float GridW(float stageW) => (int)(0.8f * stageW) - InfoW;

        /// <summary>Ô thông tin <c>ScrollPane "inventory-detail"</c>: 250 × 300; hai ô cách nhau padRight 5 + padLeft 5.</summary>
        public const float InfoW = 250, PaneH = 300, PaneGap = 10;

        /// <summary>Lề của bảng <c>n</c> (<c>draw-bg-dlg-white</c>) quanh nội dung: trái, phải, dưới 20; trên 44 (hàng bảng tên padTop −58).</summary>
        public const float PadX = 20, PadTop = 44, PadBottom = 20;

        /// <summary>Hàng trống cuối bảng (chỗ của hàng tiền và nút Mua, vẽ riêng).</summary>
        public const float BottomRow = 40;

        /// <summary>Rộng khung = lưới + 10 + 250 + 2·20 (904 khi W = 1068).</summary>
        public static float FrameW(float stageW) => GridW(stageW) + PaneGap + InfoW + 2 * PadX;

        /// <summary>Cao khung = 44 + 300 + 40 + 20 = 404.</summary>
        public const float FrameH = PadTop + PaneH + BottomRow + PadBottom;

        /// <summary>
        /// Khung giữa sân khấu: <c>sqat.a8</c> đặt Dialog (0, 0, W, H), contentTable có spaceBottom 6 nên đỉnh khung (y xuống) =
        /// <c>H − 6 − ⌊(H − 6 − h)/2⌋ − h</c> (45 khi H = 500); x = (W − w)/2 (82 khi W = 1068).
        /// </summary>
        public static Rect Frame(float stageW, float stageH)
        {
            float w = FrameW(stageW);
            float top = stageH - 6 - Mathf.Floor((stageH - 6 - FrameH) / 2) - FrameH;
            return new Rect((stageW - w) / 2, top, w, FrameH);
        }

        /// <summary>
        /// Màn dọc: <c>sqhr.a()</c> 0x2c9d494 đọc <c>sqo.g</c> (0x2c9ec70) vào <c>t</c> (giả lập 04/12, scratchpad w5emu/hr.py). Khi <c>t</c>:
        /// bề rộng bảng <c>f = min(sqo.h, 400) − 20 − 20</c> = 360, lưới <c>sqck(360)</c> ô 360 × 250 một hàng, ô thông tin <c>sqcn(360)</c>
        /// 360 × 250 <c>padTop(8)</c> hàng dưới, hàng trống cuối cao 88 (ngang 40). Khung (bảng <c>n</c>) 400 × 660, đặt như bản ngang
        /// (<c>sqat.a(W, S, o, t)</c> với <c>t</c> đúng: Dialog lấp stage tỉ lệ 1; giả lập <c>sqat</c> 0x28f6f60). Hàng tiền:
        /// <c>sqhr.draw</c> 0x2cb6868 gọi <c>sqdn.a(Batch, x + 20, y + 20 + 48, w − 40)</c> (y lên) → <c>sqdn.a4</c> 0x381c0c4: ba ô rộng
        /// <c>sqdn.b(360)</c> = (360 − 20)/3 = 113, cách 10, cao 32, đỉnh = đáy khung − 20 − 48 − 32. Nút Mua và nút đóng theo công thức
        /// ngang (<c>c3</c> 0x2caf590, <c>b2</c> 0x2cae48c không đọc cờ).
        /// </summary>
        public static class Portrait
        {
            public const float MaxW = 400, PaneH = 250, InfoTop = 8, BottomRow = 88;
            public const float MoneyGap = 10, MoneyLift = 48;

            public static float FrameW(float stageW) => Mathf.Min(stageW, MaxW);
            public static float ContentW(float stageW) => FrameW(stageW) - 2 * PadX;
            public const float FrameH = PadTop + PaneH + InfoTop + PaneH + BottomRow + PadBottom;
            public static float InfoY => PadTop + PaneH + InfoTop;
            public static int MoneyW(float contentW) => (int)(contentW - MoneyGap) / 2;
            public static float MoneyTop => FrameH - PadBottom - MoneyLift - MoneyH;
            public static int Columns(float contentW) => Mathf.Max(1, (int)((contentW - 2 * PaneInset - 2 * GridPadX + CellGap) / Step));

            public static Rect Frame(float stageW, float stageH)
            {
                float w = FrameW(stageW);
                float top = stageH - 6 - Mathf.Floor((stageH - 6 - FrameH) / 2) - FrameH;
                return new Rect((stageW - w) / 2, top, w, FrameH);
            }
        }

        /// <summary>Nền mờ <c>com.d.sqk.aA</c> = ui/dim_overlay vẽ đầu tiên trong <c>sqhr.draw</c> trên cả Dialog (0, 0, W, H).</summary>
        public const string Dim = "ui/x1/dim_overlay";
        public static readonly Vector4 DimSlice = new Vector4(4, 4, 4, 4);

        /// <summary>Nền hai ô (style của ScrollPane "inventory"): panel_list, lề 14; nội dung lùi vào 14.</summary>
        public const float PaneInset = 14;

        /// <summary>
        /// Lưới <c>com.g.t.sqck</c>: ô 48 (<c>g</c>), cách 2 (<c>i</c>), lề trái 14 (<c>h</c>). Ô đầu đo trên ảnh máy ở (130,1; 106,5):
        /// x = ô + 14 + 14 khớp; y = ô + 17,5 (lề trên của <c>sqck.layout</c> chưa giả lập).
        /// </summary>
        public const float Cell = 48, CellGap = 2, Step = Cell + CellGap, GridPadX = 14, GridTop = 17.5f;

        /// <summary>Số cột: <c>(rộng lưới − 2·14 − 2·14 + 2) / 50</c> (11 khi W = 1068, như ảnh Nón Nam).</summary>
        public static int Columns(float stageW) => Mathf.Max(1, (int)((GridW(stageW) - 2 * PaneInset - 2 * GridPadX + CellGap) / Step));

        /// <summary>Chữ ô thông tin <c>com.g.t.sqcn</c>: lùi 14 trong ô (730, 103, 222, 272 khi W = 1068).</summary>
        public const float InfoInset = 14;

        /// <summary>Tên món: regular18 (<c>sqey.J</c>), màu <c>sqb.p</c> navy; dòng sau regular16 (<c>sqey.I</c>), bước 20 (ảnh máy: 21,0 rồi 20,0).</summary>
        public const float NameSize = 18, NameH = 22, LineSize = 16, LineH = 20;

        /// <summary>Chữ "Chọn vật phẩm…": regular16 đen, giữa, xuống dòng trong 222.</summary>
        public const float PlaceholderSize = 16;

        /// <summary>Nút Mua <c>com.g.t.sqff</c> 140 × 42 (blue), ở (x + w − 20 − 140, đáy khung − 14 − 42) = (826, 393) khi W = 1068.</summary>
        public const float BuyW = 140, BuyH = 42, BuyRight = 20, BuyBottom = 14;

        /// <summary>
        /// Hàng tiền <c>com.g.t.sqdn.a(Batch, x, y)</c>: ô ui/box_money (lề 12) cao 32, từ x = khung + 20, đỉnh 403 (= đáy khung
        /// − 46: <c>sqhr.draw</c> vẽ ở y + 20 của bảng <c>o</c>, không cộng 6 của contentTable; ảnh máy 402,8). Game gốc có ba ô
        /// 160 cách 10 (dải rộng 500); bản làm lại chỉ có Xu và Kim nên hai ô chia đều dải đó. Cửa hàng trả bằng vật phẩm: một ô
        /// <see cref="MoneyTokenW"/> như gốc.
        /// </summary>
        public const float MoneyX = 20, MoneyGap = 10, MoneyBottom = 46, MoneyTokenW = 160, MoneyH = 32;
        public const float MoneyW = (3 * MoneyTokenW + MoneyGap) / 2, MoneyStep = MoneyW + MoneyGap;

        /// <summary>Icon ở x + 6, giữa ô theo chiều cao; chữ ở x + 6 + rộng icon + 3, regular16 đen.</summary>
        public const float MoneyIconX = 6, MoneyTextGap = 3, MoneySize = 16;

        /// <summary>Icon tiền <c>sqh.E</c> m-xu 21 × 20, <c>sqh.D</c> m-gold 29 × 18.</summary>
        public static readonly Vector2 XuIcon = new Vector2(21, 20), GoldIcon = new Vector2(21, 21);     // gốc m-gold 29 × 18; viên kim cương Kim, cỡ như Xu

        /// <summary>
        /// Icon sau chữ "Giá mua: N" ở x + rộng chữ + 2 (1.2.0 <c>com.g.a.sqm.a2</c> 0x28455bc: <c>sqdr.b(Batch, loại, x + w + 2, y)</c>,
        /// dòng trả vật phẩm <c>sqdr.a(Batch, sqh.bZ, x + w + 2, y)</c>; giả lập).
        /// </summary>
        public const float CoinGap = 2;

        /// <summary>
        /// Cửa hàng trả bằng vật phẩm (Cửa hàng Lôi Đài, 1.2.0; docs/app/hud-windows.md#cửa-hàng-lôi-đài-giới-hạn-tuần). Game gốc chỉ
        /// nhận vật phẩm <see cref="TokenItem"/> (<c>sqhw.draw</c> 0x2df8e9c <c>cmp w8, 0x2cc</c>): hàng tiền chỉ còn một ô (ô đầu, chỗ
        /// và cỡ như ô Xu, cả màn dọc: <c>sqdr.a(Batch, sqh.bZ, số trong túi, x, y)</c> không có tham số rộng) với icon
        /// <see cref="TokenIcon"/> (<c>sqh.bZ</c> = <c>new sqc("ld_icon_token", …, 20, true)</c>, ảnh 40 × 40 bậc 2) và số món trong
        /// túi; cùng icon ấy sau "Giá mua" và trong hộp số lượng. Vật phẩm trả khác: icon của vật phẩm [project đặt].
        /// </summary>
        public const int TokenItem = 716;
        public const string TokenIcon = "unclassified/ld_icon_token";
        public static readonly Vector2 TokenIconSize = new Vector2(20, 20);

        /// <summary>
        /// Ô dòng hết lượt tuần (<c>com.mh.t.sqt.a(Batch, x, y)</c> 0x1f72660 khi <c>sqaa.b(sqt)</c>): màu batch nhân 0,45 (r, g, b; giữ
        /// alpha) chỉ khi vẽ hình món, khôi phục trước ổ khoá và chữ.
        /// </summary>
        public const float SoldOutTint = 0.45f;

        /// <summary>Hộp số lượng <c>com.g.e.sqhz</c> (jadx <c>a1</c>).</summary>
        public static class Ask
        {
            /// <summary>Nhãn "Mua " + tên: rộng 380, lb-regular-16 đen, giữa, xuống dòng.</summary>
            public const float LabelW = 380, LabelSize = 16;

            /// <summary>Hàng số: ảnh − (<c>sqk.K</c> = ui/icon_minus.png) và + (<c>sqk.L</c> = ui/icon_plus.png, <c>sqk.b</c>) 32, ô nhập
            /// 120 × 36 (lề trái/phải 10).</summary>
            public const float StepSize = 32, FieldW = 120, FieldH = 36, FieldPad = 10;
            public const string Minus = "ui/x1/icon_minus", Plus = "ui/x1/icon_plus";

            /// <summary>Hàng tổng <c>com.g.e.sqij</c>: rộng 380, padTop 8, regular16 DARK_GRAY (cờ <c>f</c> thì ORANGE).</summary>
            public const float TotalTop = 8, TotalH = 20;

            /// <summary>Nút Mua (blue-bd-2-16) và Hủy (btn-gray-bd-16): 100 × 36, padTop 10, cách 10 + 10.</summary>
            public const float ButtonW = 100, ButtonH = 36, ButtonTop = 10, ButtonPad = 10, ButtonSize = 16;

            /// <summary>Lề bảng 5, lề hộp 10 (<c>pad(10)</c>).</summary>
            public const float TablePad = 5, DialogPad = 10;

            public const float LabelH = 22;
        }
    }
}
