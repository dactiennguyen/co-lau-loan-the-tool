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
        public const string MineCard = "ui/x1/row_card_selected";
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
    }
}
