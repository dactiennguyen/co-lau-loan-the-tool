namespace Games.Core.Art
{
    /// <summary>
    /// Ngoại hình và đồ đang mặc của một nhân vật, đủ để ghép hình như game (docs/app/character-sprites.md#mặc-đồ):
    /// giới tính và Ẩn Nón (byte 32 và 53 của s2c/1167), tấm mũ, áo, vũ khí (trangBị[0..2]), tấm tóc và mặt.
    /// Số tấm nhỏ hơn 1 là ô trống.
    /// </summary>
    public struct CharacterLook
    {
        public const int Body = 99000, MaleClothing = 79800, FemaleClothing = 79900, WoodenSword = 89900;

        public int gender;      // 0 nam, 1 nữ
        public bool hideHat;    // Ẩn Nón: vẽ tóc dù đang đội mũ
        public int hat, clothing, weapon;
        public int hair, face;
        /// <summary>
        /// Cấp cường hoá (+N) và mã hệ (1, 2, 4) của vũ khí, chọn hiệu ứng sáng (<see cref="WeaponFx.Code"/>). Người khác:
        /// <c>sqcc.aq</c>, <c>sqcc.ar</c> (hai byte giữa bản ghi người chơi, sqpv.a(sqm, sqcc)); của mình: vật phẩm đang cầm.
        /// </summary>
        public int weaponLevel, weaponElement;

        /// <summary>Số hiệu ứng vũ khí (<c>sqi.a(cấp, hệ, bật)</c>); <paramref name="enabled"/> = false cho người khác khi tắt cài đặt.</summary>
        public int FxCode(bool enabled = true) => WeaponFx.Code(weaponLevel, weaponElement, enabled);

        /// <summary>
        /// Kênh đổi màu của lớp <paramref name="slot"/> (<c>com.mh.ac.sqa.a(int)</c> 0x2179834): ô 0, 1 (thân, mặt) màu da; ô 2
        /// (tóc hoặc mũ) màu tóc; ô 3, 4 (áo, vũ khí) không đổi màu. Bảng màu lấy của chính nhân vật: <c>sqci.f(kênh)</c> 0x96a360
        /// trả <c>sqcc.Z</c> (tóc) hoặc <c>sqcc.ab</c> (da).
        /// </summary>
        public static int RecolorChannel(int slot) => slot < 2 ? 1 : slot == 2 ? 2 : 0;

        /// <summary>
        /// Năm lớp theo thứ tự vẽ, như com.mh.sqbr.a(sqcc, …) dựng mảng sqci.x: thân, mặt, mũ hoặc tóc, áo, vũ khí.
        /// Mũ thay hẳn lớp tóc (tóc không vẽ bên dưới); ô áo trống vẽ áo mặc định theo giới, ô vũ khí trống vẽ kiếm gỗ.
        /// </summary>
        public int[] Layers() => new[]
        {
            Body,
            face,
            hat >= 1 && !hideHat ? hat : hair,
            clothing >= 1 ? clothing : DefaultFor(3),
            weapon >= 1 ? weapon : DefaultFor(4),
        };

        /// <summary>Tấm thay thế khi tấm của lớp <paramref name="slot"/> không có (game: sqbr.a(sqbr, int)).</summary>
        public int DefaultFor(int slot) => slot switch
        {
            0 => Body,
            2 => hair,
            3 => gender == 1 ? FemaleClothing : MaleClothing,
            4 => WoodenSword,
            _ => 0,
        };
    }
}
