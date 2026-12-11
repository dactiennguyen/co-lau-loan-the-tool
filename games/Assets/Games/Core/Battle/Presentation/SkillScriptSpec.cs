using System.Collections.Generic;

namespace Games.Core.Battle.Presentation
{
    // docs/app/battle-skills.md#từng-kỹ-năng-trong-a74
    public static class SkillScriptSpec
    {
        public const int Diagonal = 180;
        public const int FirstDelay = 10;
        public const int CellDelayBase = 10, CellDelayRandom = 15, MeteorDelayRandom = 20, Meteor = 4008, MeteorSheet = 4000;
        public const int ColumnDelayRandom = 7, ColumnDelayBase = 4, LavaDelayBase = 10;
        public const int SnowDelayRandom = 15, SnowDelayBase = 10;
        public const int RingDelayBase = 10, RingDelayStep = 4;
        public const int PalmWait = 4;
        public const int HealRaise = 10;
        public const int ShockReach = 60, ShockDrop = 6, PoisonDrop = 6;
        public const int PhoenixRow = 7;
        public const int ChainLifeBase = 15, ChainHitBase = 9, ChainStep = 5;
        // Chủ game đặt 11/12, khác gốc: chuỗi sét 2000 chỉ dài theo tối đa 4 điểm (mức cấp 1, phá 3 quân); phá nhiều quân hơn thì
        // các tia hiện dày hơn trong cùng khoảng đó (SkillChain.RevealWait), để chiêu Lôi cấp cao không chờ 2,5 s mỗi lần.
        public const int ChainPacedPoints = 4;
        public const int PillarDelayBase = 15, PillarDelayStep = 2, PillarDelayRandom = 10;
        public const int OrbDelay = 0;
        public const int PillarBodyRaise = 10, PillarBodyLead = 15;
        public const int LateHitFloor = 10, LateHitBars = 6;
        public static readonly IReadOnlyList<string> CastSounds = new string[] { "skill_cast_fire", "skill_cast_lightning", "skill_cast_ice" };

        public static readonly IReadOnlyList<IReadOnlyList<int>> Struck =
        new int[][] {
            new[] { 1000, 32, 22 }, new[] { 4000, 32, 22 }, new[] { 4008, 32, 22 },
            new[] { 1004, 26, 16 }, new[] { 1005, 20, 10 }, new[] { 4005, 26, 16 },
            new[] { 1006, 36, 26 }, new[] { 1007, 30, 11 }, new[] { 1008, 10, 4 },
            new[] { 2003, 36, 26 }, new[] { 2004, 20, 10 }, new[] { 2006, 16, 10 },
            new[] { 4003, 15, 16 }, new[] { 4006, 20, 10 }, new[] { 2008, 32, 22 },
        };

        public const int HealBars = 10;

        // docs/app/battle-skills.md#chờ-sau-kỹ-năng-sqnca46
        public static class Wait
        {
            public const int Back = 3;
            public const int MeteorFloor = 15, ColumnFloor = 10;
            public const int Unknown = -3;

            public static readonly IReadOnlyList<IReadOnlyList<int>> Fixed =
            new int[][] {
                new[] { 1002, 7 }, new[] { 2001, 7 }, new[] { 2002, 7 }, new[] { 1004, 7 }, new[] { 1005, 7 }, new[] { 1008, 7 },
                new[] { 2004, 7 }, new[] { 4005, 7 }, new[] { 1003, 37 }, new[] { 2005, 37 }, new[] { 4004, 37 },
                new[] { 2003, 11 }, new[] { 4001, 11 }, new[] { 4002, 12 }, new[] { 4003, 10 }, new[] { 2006, 2 }, new[] { 2008, -3 },
            };
        }

        // docs/app/battle-skills.md#sqob-2006-bách-lôi-uy-vũ
        public static class Bolt
        {
            public const int Rise = 4, Spread = 150, Delay = 6;
            public const int LeftGap = 68, RightGap = 12, FarRight = 124, FarLeft = 112, RowShift = 40;
            public const int Tail = 3, TailStart = -40, TailStep = 20;
        }

        // docs/app/battle-skills.md#biểu-tượng-tănggiảm-chỉ-số-sqop
        public static class Icons
        {
            public static readonly IReadOnlyList<int> Codes = new int[] { 1002, 2001, 2002 };
            public static readonly IReadOnlyList<int> Types = new int[] { 1, 0, 2 };
            public const int Debuff = 1;
        }

        // docs/app/battle-skills.md#âm-thứ-hai-của-a74-sqfpd
        public static class SkillSounds
        {
            public const string Prefix = "skill_";
            public static readonly IReadOnlyList<int> Codes =
            new int[] {
                1000, 1001, 1004, 1005, 1006, 1007, 1008, 2000, 2003, 2004, 2006, 2007, 2008,
                4000, 4001, 4002, 4003, 4005, 4006, 4007, 4008,
            };
        }

        // docs/app/battle-skills.md#kỹ-năng-kiếm-1003-2005-4004
        public static class Sword
        {
            public static readonly IReadOnlyList<int> Codes = new int[] { 1003, 2005, 4004 };
            public static readonly IReadOnlyList<string> Sounds = new string[] { "skill_slash_fire", "skill_slash_lightning", "skill_slash_ice" };
            public const int HitDelay = 10, HitCount = 34, HitTicks = 24;
        }
    }
}
