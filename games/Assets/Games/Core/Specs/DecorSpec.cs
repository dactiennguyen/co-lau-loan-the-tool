namespace Games.Core.Specs
{
    // docs/app/character-sprites.md#cánh-sau-lưng
    public static class WingSpec
    {
        public const int MetaOffset = 99;
        public const int None = 0;
        public const int ItemType = 4;
        public static readonly int[] ActionByMotion = { 0, 1, 2 };
        public const int Hidden = -1;

        public static int Action(int motion) => motion >= 0 && motion < ActionByMotion.Length ? ActionByMotion[motion] : Hidden;
    }

    // docs/app/character-sprites.md#hào-quang
    public static class AuraSpec
    {
        public const int MetaBase = 9109;
        public const int None = 0;
        public static readonly int[][] PartsByType = { new int[0], new[] { 1 }, new[] { 2 }, new[] { 3 }, new[] { 3, 2 } };
        public const int OffsetX = 13, OffsetXFlipped = 3;
        public const int OffsetYDivisor = 3;
        public const float ScaledNumerator = 3, ScaledDenominator = 2;

        public static int[] Parts(int type) => type > 0 && type < PartsByType.Length ? PartsByType[type] : PartsByType[0];
    }

    // docs/app/character-sprites.md#thú-cưng
    public static class PetSpec
    {
        public const int First = 9300, Last = 9399;
        public const int SpawnBehind = 48;
        public const int GroundProbeUp = 48;
        public const int StandBit = 0x10;
        public const string BaseRole = "base";

        public static bool Valid(int id) => id >= First && id <= Last;

        // docs/app/character-sprites.md#thú-cưng-còn-mở
        public static class Open
        {
            public const float UnitsPerPetPixel = 1f;
        }
    }

    // docs/app/map-players.md#nội-suy-vị-trí
    public static class PlayerTrackSpec
    {
        public const long DelayMs = 200;
        public const int Stand = 0, Run = 1, Ladder = 2, Slash = 4, Jump = 5, Fall = 6, Land = 7, LadderMove = 8;
    }
}
