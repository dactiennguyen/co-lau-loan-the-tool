using System.Collections.Generic;

namespace Games.Core.Battle.Rules
{
    // docs/app/battle-screen.md#viên-cờ-commhsqck
    public static class BattleBoardSpec
    {
        public const int Cell = 42;
        public const int Grid = 8;
        public const int Border = 2;
        public const int Half = Cell / 2;
        public const int RowHidden = 0, RowIdle = 1, RowClear = 2, RowFall = 3, RowSwap = 4, RowBox = 5;

        public static readonly IReadOnlyList<int> ClearFrames = new int[] { 1, 1, 2, 3, 4, 4, 5, 6 };

        public const int SwapStep = 14;
        public const int FallStep = 14;
        public const int BounceTicks = 10;
        public const int BounceMax = 14;
        public const float BounceGain = 0.25f;
        public const float BounceDecay = 3.5f;
        public const float BounceFrequency = 2.5f;
        public const float BounceSquash = 0.025f;
        public const float WidthGain = 0.6f;
        public const float StretchMax = 0.1f;
        public const float StretchGain = 0.0015f;
        public const int BoxSize = 42;
        public const int BoxStep = 3;

        public const int RefillStartRow = -Border;

        public static readonly IReadOnlyList<int> SheetOfCode = new int[] { 0, 1, 2, 3, 4, 5 };
        public const int FireSwordCode = 10, FireSwordSheet = 8;
        public const int LevelStride = 10;
        public const int GoldCode = 70, GoldSheet = 6;

        // docs/app/battle-screen.md#chạm-chọn-gợi-ý
        public static class Cursor
        {
            public const int Loop = 7;
            public const int GlideMin = 1;
            public const int GlideDivisor = 2;
            public const int HintCycle = 7;
            public const int HintNear = 8, HintFar = 9, HintSwitch = 3;
            public const int StartCell = 4 * Grid + 3;
            public static readonly IReadOnlyList<int> HintTransform = new int[] { 5, 3, 6, 0 };
            public static readonly IReadOnlyList<int> HintAnchor = new int[] { 6, 17, 10, 33 };
            public static readonly IReadOnlyList<int> HintDx = new int[] { 1, 0, -1, 0 }, HintDy = new int[] { 0, 1, 0, -1 };
            public const int ArrowSwitch = 3;
            public static readonly IReadOnlyList<int> ArrowTransform = new int[] { 5, 3, 6, 0 };
            public static readonly IReadOnlyList<int> ArrowAnchor = new int[] { 6, 17, 10, 33 };
            public static readonly IReadOnlyList<int> ArrowNearDx = new int[] { 15, 0, -14, 0 }, ArrowNearDy = new int[] { -2, 18, 1, -17 };
            public static readonly IReadOnlyList<int> ArrowFarDx = new int[] { 16, 0, -15, 0 }, ArrowFarDy = new int[] { -2, 19, 1, -18 };
        }

        // docs/app/battle-screen.md#chạm-chọn-gợi-ý
        public static class Region
        {
            public const int Rot180 = 3, Rot90 = 5, Rot270 = 6;
            public const float Angle180 = -180, Angle90 = -90, Angle270 = -270, Upright = 0;
        }

        // docs/app/battle-screen.md#ánh-chớp-khung
        public static class Flash
        {
            public static readonly IReadOnlyList<float> Alpha = new float[] { 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1f / 3, 2f / 3, 1, 0, 1f / 3, 2f / 3 };
            public const string Frame = "mb_board_frame_flash", FrameRed = "mb_board_frame_red_flash";
        }

        // docs/app/battle-screen.md#ăn-nổ-rơi-dây-chuyền
        public static class Fire
        {
            public static readonly IReadOnlyList<int> Sheets = new int[] { 9201, 9202, 9203 };
            public const int ExplodeAction = 1;
            public const int Ticks = 9;
        }
    }
}
