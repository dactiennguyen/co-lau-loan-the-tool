namespace Games.Core.Specs
{
    // docs/app/battle-screen.md#viên-cờ-commhsqck
    public static class BattleBoardSpec
    {
        public const int Cell = 42;
        public const int Grid = 8;
        public const int Border = 2;
        public const int Half = Cell / 2;
        public const int SheetFrames = 7;
        public const int RowHidden = 0, RowIdle = 1, RowClear = 2, RowFall = 3, RowSwap = 4, RowBox = 5;

        public static readonly int[] ClearFrames = { 1, 1, 2, 3, 4, 4, 5, 6 };

        public const int SwapStep = 14;
        public const int FallStep = 14;
        public const int BounceTicks = 10;
        public const int BounceMax = 14;
        public const int BounceDivisor = 4;
        public const float BounceDecay = 3.5f;
        public const float BounceFrequency = 2.5f;
        public const float BounceSquash = 0.025f;
        public const float WidthGain = 0.6f;
        public const float StretchMax = 0.1f;
        public const float StretchGain = 0.0015f;
        public const int BoxSize = 42;
        public const int BoxStep = 3;

        public const int RefillStartRow = -Border;

        public static readonly int[] SheetOfCode = { 0, 1, 2, 3, 4, 5 };
        public const int FireSwordCode = 10, FireSwordSheet = 8;
        public const int LevelStride = 10;
        public const int GoldCode = 70, GoldSheet = 6;

        // docs/app/battle-screen.md#chạm-chọn-gợi-ý
        public static class Cursor
        {
            public const int Loop = 7;
            public const int GlideMin = 2;
            public const int GlideDivisor = 2;
            public const int HintCycle = 7;
            public const int HintNear = 8, HintFar = 9, HintSwitch = 3;
        }

        // docs/app/battle-screen.md#ăn-nổ-rơi-dây-chuyền
        public static class Fire
        {
            public static readonly int[] Sheets = { 9201, 9202, 9203 };
            public const int ExplodeAction = 1;
            public const int Ticks = 9;
            public const int Variant = 0;
        }
    }
}
