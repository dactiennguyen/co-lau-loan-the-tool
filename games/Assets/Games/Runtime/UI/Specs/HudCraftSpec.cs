namespace Games.UI.Specs
{
    /// <summary>
    /// Cửa sổ Chế tạo = <c>com.g.e.sqad</c> với n ô (captures/evidence-craft-0312/README.md): khung, tab, chữ, nút, dải tiền như Luyện đá
    /// (<see cref="HudSmithSpec"/>); chỉ lưới khác vì <c>com.g.t.sqfs</c> căn giữa khi ít hơn 6 ô.
    /// </summary>
    public static class HudCraftSpec
    {
        /// <summary>
        /// Lưới <c>sqfs</c> trong ScrollPane "inventory" 330 × 248 (nền lề 14, rộng trong 302): c = min(6, n) cột, ô đầu ở
        /// 14 + (302 − (48c + 2(c − 1))) / 2 (<c>sqfe.a(F,I,I,I)</c>; emu: n = 2 → 102, 152; n = 3 → 77, 127, 177; n = 24 → 2), hàng đầu
        /// cách đỉnh 3 + 14 = 17, ô 48 bước 50.
        /// </summary>
        public static class Cells
        {
            public const int Columns = 6;
            public const float Inset = 14, Inner = 302, Size = 48, Gap = 2, Step = 50, Top = 17;

            public static float Left(int cells)
            {
                int c = cells < Columns ? (cells < 1 ? 1 : cells) : Columns;
                return Inset + (Inner - (Size * c + Gap * (c - 1))) / 2;
            }
        }
    }
}
