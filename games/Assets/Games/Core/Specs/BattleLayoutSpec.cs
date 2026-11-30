namespace Games.Core.Specs
{
    // docs/app/battle-screen.md#bàn-cờ
    public static class BattleLayoutSpec
    {
        public const int BoardScaleMin = 50, BoardScaleMax = 300;
        public const int CellAt100Max = 56;
        public const int LandscapeTrim = 109;
        public const float MaxCellTrimH = 31.24f;
        public const int MaxCellTrimW = 458;
        public const float TopFitTrim = 92.62f;
        public const int TopFitBase = 81;
        public const float TopTrim = 23.24f, TopBase = 11.62f;

        // docs/app/battle-screen.md#hai-bên-chân-dung-tên-thanh
        public static class Side
        {
            public const int LeftGap = 221, RightGap = 14;
            public const int Raise = 16, MinTop = 48;
            public const int Width = 207;
            public const int PanelTop = 24;
            public const int PanelHeightShort = 52, PanelHeightTall = 60, ShortShift = 12;
            public const int TroughX = 12, TroughY = 29, TroughW = 183, TroughH = 18;
            public const int HpX = 15, HpY = 32, HpW = 177, HpH = 12;
            public const int BarW = 183, BarH = 14, FillW = 179, FillH = 10, FillInset = 2;
            public const int BadgeLeftX = 32, BadgeRightX = 175, LineY = 13;
            public const int BadgeW = 64, BadgeH = 26;
            public const int NameLeftX = 68, NameRightX = 4, NameW = 135;
            public const float FlipCenter = 103.5f;
        }

        // docs/app/battle-screen.md#hai-bên-chân-dung-tên-thanh
        public static class Spots
        {
            public const int Arena = 360;
            public static readonly int[] X = { 0, -30, -50, 370, 400, 410 };
            public const int PhoneY = 350, DesktopY = 395;
            public const int RightGap = 52;
            public const int TierLeft = -60, TierRight = 32;
            public const int Tier = 2;
        }

        // docs/app/battle-screen.md#banner-thắngthua
        public const int BannerRaise = 15;
    }
}
