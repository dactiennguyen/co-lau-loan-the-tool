using System.Collections.Generic;

namespace Games.Dev
{
    // docs/app/map-players.md#người-chơi-giả-trong-dev
    static class MockPlayersSpec
    {
        public const int DefaultCount = 3;
        public const int FirstId = 900001;
        public static readonly string[] Names = { "NguoiChoiA", "NguoiChoiB", "NguoiChoiC", "NguoiChoiD" };
        public static readonly int[] OffsetX = { -110, 120, 230, -220 };
        public static readonly int[] Gender = { 1, 0, 1, 0 };
        public static readonly int[] Level = { 61, 47, 88, 30 };
        public static readonly int[] Hp = { 1650, 980, 12345, 400 };
        public static readonly int[] HpMax = { 2100, 1460, 15020, 640 };
        public static readonly int[] Wing = { 130000, 130100, 0, 0 };
        public static readonly int[] Aura = { 0, 0, 4, 1 };
        public static readonly int[] Pet = { 9302, 0, 9300, 9301 };
        public const int HeroPet = 9300;
        public static readonly int[] Hat = { 0, 91100, 0, 0 };
        public static readonly int[] Clothing = { 77400, 71300, 70300, 0 };
        public static readonly int[] Weapon = { 83100, 80000, 400300, 0 };
        public static readonly int[] WeaponPlus = { 12, 5, 16, 0 };
        public static readonly int[] WeaponElement = { 2, 1, 4, -1 };
        // Hệ nhân vật (1 Hỏa, 2 Lôi, 4 Thủy, 0 chưa có): đủ ba hệ và một người chưa có hệ; mã khác là sai.
        public static readonly IReadOnlyList<int> Element = new[] { 2, 4, 0, 1 };
        public static readonly bool[] Walks = { false, true, false, false };
        public const int WalkRange = 96, WalkStep = 12, MoveEveryMs = 100;
    }
}
