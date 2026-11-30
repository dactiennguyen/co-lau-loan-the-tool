namespace Games.Core.Specs
{
    // docs/app/character-creation-options.md
    public static class CharacterOptionSpec
    {
        public static readonly string[] Titles = { "Giới Tính", "Khuôn Mặt", "Kiểu Tóc", "Màu Da", "Màu Tóc", "Hệ" };

        public static readonly int[] ElementIds = { 1, 2, 4 };
        public static readonly string[] ElementNames = { "Hỏa", "Lôi", "Thủy" };
        public static readonly string[] GenderNames = { "Nam", "Nữ" };

        public static readonly uint[] HairKeep =
            { 0xFF525252, 0xFFBFBFBF, 0xFFFFFFFF, 0xFFA8A8A8, 0xFFBDC3FF, 0xFF3A3B59, 0xFF262640, 0xFF56566C, 0xFF77778D };
        public static readonly uint[] SkinKeep = { 0xFFF2F2F2, 0xFFFED3BA, 0xFF963903, 0xFFFB650E, 0xFFFC9255 };
        public const uint HairKeepSwatch = 0xFF4E4C63;
        public const uint SkinKeepSwatch = 0xFFFFCCB1;

        public static readonly int[] MaleHair = { 50100, 50400, 50500 }, FemaleHair = { 50000, 50200, 50300 };
        public static readonly int[] MaleFaces = { 60300, 60400, 60500, 60600, 60700 }, FemaleFaces = { 60000, 60100, 60200, 60800, 60900 };
        public static readonly string[] MaleHairNames = { "Ngố", "Nhím", "Thư Sinh" }, FemaleHairNames = { "Đuôi Gà", "Ngắn", "Búi" };
        public static readonly string[] MaleFaceNames = { "Khôi Ngô", "Vui Vẻ", "Chất Phác", "Đa Nghi", "Kiên Định" };
        public static readonly string[] FemaleFaceNames = { "Dễ Thương", "Chất Phác", "Vui Vẻ", "Kiên Định", "Ngây Thơ" };

        public static readonly string[] HairColorNames =
        {
            "Đen", "Bạc", "Xám", "Đỏ", "Cam", "Vàng", "Hồng", "Nâu",
            "Xanh dương", "Xanh da trời", "Xanh xám", "Xanh ngọc lam", "Xanh lá", "Xanh neon", "Tím",
        };
        public static readonly string[] SkinColorNames = { "Vàng", "Trắng", "Đen", "Tái", "Đỏ" };

        public static readonly uint[] HairColors =
        {
            0, 0xFFD1F9FF, 0xFF82817E, 0xFFCA1C19, 0xFFD35616, 0xFFD8CE27, 0xFFEA2783, 0xFF7D2909,
            0xFF335AA3, 0xFF49D2FF, 0xFF355C52, 0xFF3BB4B2, 0xFF278821, 0xFF43D540, 0xFFB934B7,
        };
        public static readonly uint[] SkinColors = { 0, 0xFFFFE9D4, 0xFFA27A4B, 0xFFE2E1E6, 0xFFFF925C };
    }
}
