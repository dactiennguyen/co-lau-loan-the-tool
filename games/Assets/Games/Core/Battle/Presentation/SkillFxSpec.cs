using System.Collections.Generic;

namespace Games.Core.Battle.Presentation
{
    // docs/app/battle-skills.md#giải-phẫu-từng-hiệu-ứng
    public static class SkillFxSpec
    {
        public const int SheetDivisor = 4;
        public const int ColumnSheet = 1006, IceSheet = 4003;
        public const int OwnAnchor = -1;
        public const int PhoenixAccel = 2;
        public const int BoltOffset = 54, BoltSpeedDiv = 6, BoltSpeedMax = 30, BoltWaitAction = 2;
        public const int PoisonOffset = 26, PoisonSpeedDiv = 6;
        public const int AnchorLeftMiddle = 6, AnchorRightMiddle = 10, AnchorBottomCenter = 33, AnchorCenter = 3, AnchorTopLeft = 0;

        // docs/app/battle-skills.md#sqny-2000-xích-lôi-công
        public static class Chain
        {
            public const string Diagonal = "2000002", Straight = "2000003";
            public const int Reveal = 5, Step = 28, Flicker = 1;
            public const int TransMirror = 2, TransRot90 = 5;
            public const int AnchorLeftTop = 20, AnchorLeftMiddle = 6, AnchorCenterTop = 17;
        }

        // docs/app/battle-skills.md#sqoa-2004-chấn-lôi-ma-công
        public static class Shock
        {
            public const int BoltStep = 2;
            public const int HeadFrame = 4, MiddleFrame = 3, TailFrame = 2;
            public const int HeadLength = 86, MiddleStep = 50, MiddleWidth = 52, TailWidth = 98, MiddleDrop = 3, TailDrop = 2;
            public const int ReachLength = 10, ReachHold = 4, ReachThird = 3;
        }

        // docs/app/battle-skills.md#sqod-2008-liên-hoàn-lôi-cầu
        public static class Orbs
        {
            public const int Max = 36, Gather = 5, Spread = 60, FlightBase = 7, FlightRandom = 10;
            public const int Fly = 1, Wait = 2, Pop = 3;
        }

        // docs/app/battle-skills.md#kỹ-năng-kiếm-1003-2005-4004
        public static class Sword
        {
            public const int Rows = 3, RowFirst = 30, RowStep = 25, Spread = 10, JitterX = 5, JitterY = 10;
            public const int Wait = 25, WaitRandom = 6;
            public const int SlashImage = 1003003, SlashW = 95, SlashH = 62;
            public static readonly IReadOnlyList<IReadOnlyList<int>> SlashFrames =
            new int[][] {
                new[] { 0, 0, 95, 11, 0, 54 }, new[] { 0, 11, 95, 19, 0, 43 }, new[] { 0, 30, 95, 43, 0, 17 }, new[] { 0, 73, 95, 34, 0, 7 },
            };
            public static readonly IReadOnlyList<int> SlashTicks = new int[] { 0, 0, 1, 1, 2, 2, 3, 3, 3 };
        }

        // docs/app/battle-skills.md#biểu-tượng-tănggiảm-chỉ-số-sqop
        public static class Icons
        {
            public const int Sheet = 9216, Appear = 8, BobTicks = 4, BobSteps = 7, Pitch = 15, Slot = 17, Raise = 15, Inset = 20;
            public const int Down = 3;
            public const string UpSound = "skill_buff_up", DownSound = "skill_debuff";
        }

        // docs/app/battle-skills.md#còn-mở
        public static class Open
        {
            public const bool ChainSparksFirst = true;
        }
    }
}
