using UnityEngine;

namespace Games.UI.Specs
{
    // docs/remake/portrait-mode.md#phúc-lợi: trang các tab Phúc lợi khi dọc. Giả lập 04/12 trên 1.1.2 với sqo.g = 1, trang rộng 456
    // (ScrollPane W − 44 của sqf.d(FF)). Toạ độ trong nội dung cuộn, y xuống. Chữ "giữa" = tâm (x, y), "trái" = mép trái, giữa dọc ở y.
    public static class HudWelfarePageSpec
    {
        // Phần chung của com.g.g.sqab: hàng đầu mỗi phần a(Batch, Z, S, S, Z, I, Z, F) 0x2fdb700, hàng thẻ sqad (0x2fd12b4 đặt,
        // 0x2fd4810 x thẻ, 0x2fd39f8 cuộn tới thẻ), thẻ sqd.a(Batch, I, S, Z, Array, FFFF) 0x2ee5ef0, ô quà sqd.a/b(IIFF) 0x2ee8460/0x2ee865c.
        public static class Common
        {
            /// <summary>Nhãn vàng/tím sqd.a10 (8, đỉnh + 4) 162 × 32, chữ giữa (x + 81, y + 16).</summary>
            public const float PlateX = 8, PlateDy = 4, PlateW = 162, PlateH = 32;
            /// <summary>Chữ tiến độ: khi dọc xuống dưới nhãn, trái ở (12, đỉnh + 56) (ngang: (186, đỉnh + 20)).</summary>
            public const float ProgressX = 12, ProgressDy = 56;
            /// <summary>Nút "Nhận quà" 142 × 36 ở (rộng − 148, đỉnh + 2) (sqab.f() 0x2fdb3bc).</summary>
            public const float ButtonRight = 148, ButtonDy = 2, ButtonW = 142, ButtonH = 36;
            /// <summary>Hàng đầu cao 70 khi dọc (sqab.g() 0x2fdb000 + 70; ngang 40).</summary>
            public const float HeaderH = 70;
            /// <summary>Hàng thẻ: x 4, rộng trang − 8, đệm 4 giữa thẻ và hai đầu; vùng cắt cao thẻ + 8 từ y − 4.</summary>
            public const float RowX = 4, RowTrim = 8, RowPad = 4;
            /// <summary>Ô quà 48, bước 52, 2 ô một hàng; tâm x = giữa thẻ ± bước, tâm y = y + cao · 115 / 202 (± bước theo hàng).</summary>
            public const float CellSize = 48, CellStep = 52;
            public const int CellsPerRow = 2;
            public const float LabelRatio = 27f / 202, CellMidRatio = 115f / 202;

            public static float CardStep(float cardW) => cardW + RowPad;
            /// <summary>Rộng nội dung hàng thẻ (sqad.a() 0x2fd20bc) = 4 + n · (rộng thẻ + 4).</summary>
            public static float RowContent(int n, float cardW) => RowPad + n * CardStep(cardW);
            /// <summary>x thẻ thứ i trong hàng (chưa trừ cuộn): vừa thì canh giữa, không thì từ 4 (sqad.b(I) 0x2fd4810).</summary>
            public static float CardX(int i, int n, float cardW, float rowW)
            {
                float content = RowContent(n, cardW);
                float x0 = content <= rowW ? (rowW - content) / 2 + RowPad : RowPad;
                return x0 + i * CardStep(cardW);
            }

            /// <summary>Cuộn ban đầu tới thẻ <paramref name="focus"/> (sqab.a(sqy) 0x2fe13e8: thẻ đầu chưa nhận, hết thì thẻ cuối),
            /// i = min(chỉ số · bước, max(0, nội dung − rộng)) (sqad.a(I) 0x2fd39f8).</summary>
            public static float Scroll(int focus, int n, float cardW, float rowW) =>
                Mathf.Clamp(Mathf.Max(0, focus) * CardStep(cardW), 0, Mathf.Max(0, RowContent(n, cardW) - rowW));

            public static Vector2 CellCenter(int i, int n, Rect card)
            {
                int rows = (n + CellsPerRow - 1) / CellsPerRow, row = i / CellsPerRow;
                int inRow = Mathf.Min(CellsPerRow, n - row * CellsPerRow);
                float cx = card.x + card.width / 2 + ((i % CellsPerRow) - (inRow - 1) / 2f) * CellStep;
                float cy = card.y + card.height * CellMidRatio + (row - (rows - 1) / 2f) * CellStep;
                return new Vector2(cx, cy);
            }

            /// <summary>Thanh tiến độ sqd.a(Batch, FFFF, S): máng (x, y, w, 26), phần đầy (x + 3, y + 3, (w − 6) · tỉ lệ, 20), chữ giữa (x + w/2, y + 10).</summary>
            public const float BarH = 26, BarInset = 3, BarFillH = 20, BarTextDy = 10;
        }

        // com.g.g.sqv (Online): a(F) 0x2faaa38, draw 0x2fb0f98.
        public static class Online
        {
            public const float LevelCardW = 146, LevelCardH = 202, OnlineCardW = 130, OnlineCardH = 180;
            /// <summary>Máng thăng cấp (0, 70, rộng, 216), thẻ ở y 77; phần online ở 70 + 216 + 16 = 302 (sqv.f = 16).</summary>
            public const float LevelTrough = 216, LevelRowY = 77, SectionGap = 16;
            /// <summary>Máng online cao 234 (196 khi chưa có thanh), thẻ ở đỉnh máng + 8, thanh ở đỉnh máng + 200, rộng min(360, trang − 40).</summary>
            public const float OnlineTrough = 234, OnlineRowDy = 8, BarDy = 200, BarMax = 360, BarTrim = 40;
            public static float OnlineTop => Common.HeaderH + LevelTrough + SectionGap;
            public static float Height => OnlineTop + Common.HeaderH + OnlineTrough;
        }

        // docs/app/hud-windows.md#tab-mốc-tiêu: tab riêng của bản làm lại (Mốc tiêu, Mốc nạp dùng chung số đo), ghép từ hàng đầu, thẻ, thanh của tab Online.
        public static class Spend
        {
            public const float TimeMid = 80, Trough = 98, RowDy = 8, TroughPad = 16, Gap = 12, NoteGap = 8, NoteH = 56, Pad = 8;

            public static float CardH(int cellRows) => Online.LevelCardH + Common.CellStep * Mathf.Max(0, cellRows - 2);
        }

        // com.g.g.sqn (Giftcode): a(F) 0x2f63bb8, draw 0x2f680b8.
        public static class Giftcode
        {
            /// <summary>Máng trên (0, 0, trang, 380), máng dưới (0, 392, trang, 406); trang cao 798.</summary>
            public const float TopH = 380, ListTop = 392, ListH = 406;
            public static float Height => ListTop + ListH;
            public const float TicketTop = 53, TicketSize = 64, PromptMid = 133;
            public const float InputTop = 149, InputW = 332, InputH = 56;
            public const float Warn1Mid = 225, Warn2Mid = 243, MailMid = 263;
            public const float ButtonTop = 281, ButtonW = 142, ButtonH = 36;
            /// <summary>Lời kết quả thay dòng thư, lùi 12 mỗi bên như bản ngang (sqn.draw: x 12, rộng máng − 24).</summary>
            public const float MessageInset = 12;
            /// <summary>Nhãn "Danh sách mã quà" 230 giữa ở máng dưới + 12; dòng mã x 12, y máng + 58 + 84 i, rộng trang − 24, cao 76;
            /// 3 dòng một trang (sqn.h = 3).</summary>
            public const float PlateDy = 12, PlateW = 230, RowX = 12, RowDy = 58, RowStep = 84, RowH = 76;
            public const int RowsPerPage = 3;
            /// <summary>Mã trái (dòng.x + 20, dòng.y + 24), ghi chú (+20, +52); "Đã nhập" phải ở (dòng phải − 20, dòng.y + 38).</summary>
            public const float TextDx = 20, CodeDy = 24, NoteDy = 52, UsedDy = 38;
            /// <summary>Danh sách trống: chữ giữa máng dưới.</summary>
            public static float EmptyMid => ListTop + ListH / 2;
        }

        // com.g.g.sqb (Nạp đầu, khung sqf không tab): sqf.d(FF) 0x2f0e1a0 cho ScrollPane (22, 86, W − 44, H − 112);
        // a(F) 0x2eb4f14, a(Batch) 0x2eb9160.
        public static class FirstCharge
        {
            public const float ViewTop = 86, ViewBottom = 26;
            /// <summary>Cột i: (8, 30 + 294 i, trang − 16, 260); nhãn giá 190 × 44 giữa ở cột.y − 22, chữ giữa (giữa, cột.y);
            /// ô quà tâm y cột.y + 105, tối đa 3 ô bước 56; nút "Nạp" 142 × 36 giữa ở cột.y + 197. Trang cao 30 + 294 n − 34 + 8.</summary>
            public const float ColumnX = 8, ColumnTop = 30, ColumnStep = 294, ColumnH = 260;
            public const float PriceW = 190, PriceH = 44, CellMidDy = 105, CellStep = 56, ButtonDy = 197, ButtonW = 142, ButtonH = 36;
            public const int MaxCells = 3;
            public const float BottomPad = 8;
            public static float Height(int n) => n <= 0 ? 0 : ColumnTop + n * ColumnStep - (ColumnStep - ColumnH) + BottomPad;
        }
    }
}
