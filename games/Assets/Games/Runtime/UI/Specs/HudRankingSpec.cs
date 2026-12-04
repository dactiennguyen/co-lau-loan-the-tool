using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#bxh-bảng-xếp-hạng
    public static class HudRankingSpec
    {
        public static readonly Rect Box = new Rect(288, 44, 491, 403);
        public static readonly Rect List = new Rect(18.4f, 77, 455, 308.5f);
        public const float HeadSize = 14;
        public static readonly Rect HeadRank = new Rect(13.7f, 90, 100, 22);
        public static readonly Rect HeadName = new Rect(112, 90, 200, 22);
        public static readonly Rect HeadValue = new Rect(323.7f, 90, 120, 22);
        public static readonly Rect Rows = new Rect(33, 115, 425, 207);
        public const float EmptySize = 18;
        public static readonly Rect Empty = new Rect(33, 115, 405.6f, 207);
        public static readonly Rect Mine = new Rect(33, 328.8f, 405.6f, 38);
        public const float RowTop = 2, RowStep = 43.9f, RowW = 405.6f, RowH = 38, ContentPad = 4;
        public static readonly Rect Tabs = new Rect(19.4f, 45, 453.6f, 30.5f);
        public const float TabW = 114, TabGap = 3.8f;

        // docs/app/hud-windows.md#bxh-bảng-xếp-hạng
        public static class Row
        {
            public const string MedalPrefix = "unclassified/rank_medal_";
            public const int MedalCount = 3;
            public static readonly Rect Medal = new Rect(5.6f, 3.5f, 51, 30.6f);
            public const float MedalRankSize = 16;
            public static readonly Rect MedalRank = new Rect(15.7f, 0, 30, 38);
            public const float RankSize = 24;
            public static readonly Rect Rank = new Rect(0.7f, 0, 60, 38);
            public const float NameSize = 18;
            public const float NameX = 79, NameTimedY = -1, NameW = 200, NameTimedH = 22;
            public const float AtSize = 14;
            public static readonly Rect At = new Rect(59, 19, 240, 18);
            public const float ValueSize = 16;
            public static readonly Rect Value = new Rect(300.7f, 0, 100, 38);
        }

        public const double UtcOffsetHours = 7;
        public const string AtFormat = "dd/MM/yyyy HH:mm";

        /// <summary>Khi dọc (giả lập <c>sqfr.c</c> 0x2b8ffcc với <c>sqo.g</c>): cột rộng <c>sqo.h</c> − 40 (tab, thân; ngang 455),
        /// danh sách <c>sqo.h</c> − 68 (ngang <c>com.mh.ab.sqb.a(1068)</c> = 427) cao 520 (<c>sqfr.s</c>, ngang 206), hàng của mình
        /// <c>sqb.b</c> = − 15, cột tên <c>sqb.g</c> (237 / 232); thân cao 624 (ngang 310). <c>sqfr.a(FF)</c> 0x2bbd0ec →
        /// <c>sqat.a(W, S, c, t)</c> 0x28f6f60 với t = <c>sqo.g</c>: Dialog lấp stage, tỉ lệ 1.</summary>
        public static class Portrait
        {
            public const float Column = 455, ListGrow = 624 - 310;
            public static float Grow(float stageW) => stageW - 40 - Column;
        }
    }
}
