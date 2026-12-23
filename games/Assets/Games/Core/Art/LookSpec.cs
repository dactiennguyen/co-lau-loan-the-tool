namespace Games.Core.Art
{
    // docs/app/character-sprites.md#mặc-đồ-năm-lớp-của-mọi-nhân-vật
    public static class LookSpec
    {
        public const int Body = 99000, MaleClothing = 79800, FemaleClothing = 79900, WoodenSword = 89900;
    }

    /// <summary>
    /// Cải trang (docs/app/character-sprites.md#cải-trang; game gốc 1.2.1 <c>com.mh.sqbh.a</c> 0x8a64a4 và <c>sqbh.d</c> 0x8aa0c4,
    /// captures/apk-1.2.1-vc11/notes/costume-spirit.md §2): có mã tấm cải trang (<c>as</c> ≥ 1) thì lớp thân, mặt, tóc/nón bỏ trống,
    /// lớp áo vẽ tấm cải trang, vũ khí vẽ như cũ. Tấm cải trang không có mặt nạ đổi màu.
    /// </summary>
    public static class CostumeSpec
    {
        /// <summary>Không mặc cải trang.</summary>
        public const int None = 0;
        /// <summary>Dải mã tấm cải trang (1.2.1: 140200…140600; bản làm lại thêm 140700…141100). Server gửi mã này trong trường áo của
        /// người khác (game-server/docs/rules/items.md#cải-trang).</summary>
        public const int FirstSheet = 140000, LastSheet = 149999;
        public static bool IsSheet(int graphic) => graphic >= FirstSheet && graphic <= LastSheet;
        /// <summary>Loại món cải trang (bảng it1 1.2.1: 746–749 "Mặc vào ô Cải trang để thay hình nhân vật.").</summary>
        public const int ItemType = 6;
        /// <summary>Lớp vẽ tấm cải trang: ô 3 (áo) của bộ ghép lớp (<c>mov w8,3</c> @0x8a7f74); lớp nhỏ hơn bỏ trống.</summary>
        public const int Layer = 3;
    }
}
