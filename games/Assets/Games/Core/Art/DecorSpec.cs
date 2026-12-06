using System.Collections.Generic;

namespace Games.Core.Art
{
    // docs/app/character-sprites.md#cánh-sau-lưng
    public static class WingSpec
    {
        public const int MetaOffset = 99;
        public const int None = 0;
        public const int ItemType = 4;
        public static readonly IReadOnlyList<int> ActionByMotion = new int[] { 0, 1, 2 };
        public const int Hidden = -1, Base = 0;

        public static int Action(int motion) => motion >= 0 && motion < ActionByMotion.Count ? ActionByMotion[motion] : Hidden;

        // docs/app/character-sprites.md#cánh-trong-trận
        public static readonly IReadOnlyList<int> ActionByBattleState = new int[] { 0, 2, 1, 0, 0, 1, 0, 0, 0, 1 };

        public static int BattleAction(int state) => state >= 0 && state < ActionByBattleState.Count ? ActionByBattleState[state] : Base;

        public static bool Restarts(int current, int next) => current != Base || next != Base;

        // docs/app/character-sprites.md#nhún-khi-có-cánh
        public const int BobHold = 10;
        public static readonly IReadOnlyList<int> BobSteps = new int[] { -1, 1 };
    }

    // docs/app/character-sprites.md#hào-quang
    public static class AuraSpec
    {
        public const int MetaBase = 9109;
        public const int None = 0;
        public static readonly IReadOnlyList<IReadOnlyList<int>> PartsByType = new int[][] { new int[0], new[] { 1 }, new[] { 2 }, new[] { 3 }, new[] { 3, 2 } };
        public const int OffsetX = 13, OffsetXFlipped = 3;
        public const int OffsetYDivisor = 3;
        public const float ScaledNumerator = 3, ScaledDenominator = 2;

        public static IReadOnlyList<int> Parts(int type) => type > 0 && type < PartsByType.Count ? PartsByType[type] : PartsByType[0];
    }

    // docs/app/character-sprites.md#thú-cưng
    public static class PetSpec
    {
        public const int First = 9300, Last = 9399;
        public const int ItemType = 5;
        public const int SpawnBehind = 48;
        public const int GroundProbeUp = 48;
        public const int StandBit = 0x10;
        public const string BaseRole = "base";
        public const float UnitsPerPetPixel = 1f;

        public static bool Valid(int id) => id >= First && id <= Last;

        public static (int height, int width) Stage(int screenWidth, int screenHeight)
        {
            if (screenWidth <= 0 || screenHeight <= 0) return (StageHeight, StageMinWidth);
            int wide = (int)((long)StageHeight * screenWidth / screenHeight);
            if (wide >= StageMinWidth) return (StageHeight, wide);
            return ((int)((long)StageMinWidth * screenHeight / screenWidth), StageMinWidth);
        }

        public const int StageHeight = 500, StageMinWidth = 889;

        // docs/app/character-sprites.md#thú-cưng-tệp
        public static class Sheet
        {
            public const string FlyType = "fly", Idle = "idle", Emote = "emote", VariantRole = "variant", SleepRole = "sleep";
            public const string Move = "move", Jump = "jump", Fly = "fly", Hang = "hang", IdleFlavor = "idle_flavor";
            public const int NoValue = -1, Loops = 1, Cooldown = 125, GapMin = 75, GapMax = 200, SleepAfter = 500;
            public const int SleepLoopsMin = 5, SleepLoopsMax = 10;
            public const double Weight = 1, Chance = 1;
        }

        // docs/app/character-sprites.md#thú-cưng-ngẫu-nhiên
        public static class Random
        {
            public const ulong Golden = 0x9E3779B97F4A7C15UL, MixA = 0xBF58476D1CE4E5B9UL, MixB = 0x94D049BB133111EBUL;
            public const double UnitScale = 1.0 / (1L << 53);
        }

        // docs/app/character-sprites.md#thú-cưng-mặt-đất
        public static class Ground
        {
            public const int Tile = 48;
            public const int SlopeBit = 0x40, DownRightBit = 0x02, UpRightBit = 0x01;
        }

        // docs/app/character-sprites.md#thú-cưng-đi-theo
        public static class Follow
        {
            public const int Behind = 48, BehindFlying = 96, FlyBehind = 75, FlyBehindFlying = 108;
            public const int Hover = 20, HangBelow = 3;
            public const int ProbeUp = 48, ProbeDown = 4, OwnerAirGap = 12, StartGap = 12;
            public const int CatchUpFrom = 96, CatchUpDivisor = 4, CatchUpCap = 3;
            public const int ClimbMin = 12, ClimbPerSpeed = 2, ClimbExtra = 2;
            public const int BobMin = 2, BobMax = 5;
            public const int HoverMin = 12, HoverMax = 18;
            public const int PerchDivisor = 10, PerchRound = 9, PerchMin = 1;
        }

        // docs/app/character-sprites.md#thú-cưng-đi-theo
        public static class Owner
        {
            public const int Stand = 0, Run = 1, Slash = 4;
            public static readonly IReadOnlyList<int> LadderStates = new int[] { 2, 3, 8 }, AirStates = new int[] { 5, 6, 7 };
            public const int Speed = 6;
        }

        // docs/app/character-sprites.md#thú-cưng-động-tác
        public static class Motion
        {
            public const int Idle = 0, Move = 1, Jump = 2, Fly = 3, Hang = 4;
        }

        // docs/app/character-sprites.md#thú-cưng-động-tác
        public static class Mode
        {
            public const int Move = 0, Base = 1, Variant = 2, Emote = 3, Rest = 4, Sleep = 5;
        }

        // docs/app/character-sprites.md#thú-cưng-vẽ
        public static class Smooth
        {
            public const int Limit = 96;
            public const long NoTick = -1;
        }
    }

    // docs/app/map-players.md#nội-suy-vị-trí
    public static class PlayerTrackSpec
    {
        public const long DelayMs = 200;

        // docs/app/map-players.md#toạ-độ-client
        public static class Client
        {
            public const int Num = 3, Add = 1, Den = 2;
        }
        public const int Stand = 0, Run = 1, Ladder = 2, LeaveLadder = 3, Slash = 4, Jump = 5, Fall = 6, Land = 7, LadderMove = 8;
        // docs/app/checklist/01-map.md#rea-tĩnh-0312
        public const int LeaveTicks = 2;

        // docs/app/map-players.md#chỉnh-thời-điểm
        public static class Retime
        {
            public const long MaxGap = 180, Step = 120, Clamp = 60, Divisor = 10, StandGap = 40;
            public const long QueueLeadShort = 40, QueueLeadLong = 120;
            public const int QueueLeadShortStates = 0x95, QueueLeadStateBits = 31;
        }
    }
}
