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
