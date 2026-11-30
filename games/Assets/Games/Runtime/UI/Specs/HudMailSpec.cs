using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs
    public static class HudMailSpec
    {
        public static readonly Rect Box = new Rect(170, 24, 726, 443);
        public static readonly Vector4 Grow = new Vector4(4, 1, 6, 4);
        public static readonly float[] TabX = { 178, 314.7f, 431 }, TabW = { 133, 113.3f, 116 };
        public const float TabY = 45, TabH = 29;
        public static readonly Rect List = new Rect(17, 81.5f, 345.5f, 294.5f);
        public static readonly Rect Detail = new Rect(371.4f, 81.5f, 338.6f, 294.5f);
        public const float RowX = 13, RowTop = 13.5f, RowStep = 54;
        public static readonly Rect Pick = new Rect(371.4f, 187, 338.6f, 22);
        public static readonly Rect Line = new Rect(385, 309, 310, 1);
        public static readonly Rect NoItem = new Rect(371.4f, 327, 338.6f, 22);
        public const float HintSize = 14;
        public static readonly Rect DeleteAll = new Rect(18, 387, 105.6f, 38);
        public static readonly Rect Delete = new Rect(133.6f, 387, 106.4f, 38);
        public static readonly Rect Claim = new Rect(487, 387, 105.5f, 38);
        public static readonly Rect ClaimAll = new Rect(603.5f, 387, 106.5f, 38);

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs
        public static class Row
        {
            public const float W = 300, H = 49;
            public const string Card = "ui/x1/row_card", CardRead = "ui/x1/row_card_dim";
            public const string IconOpen = "ui/x1/icon_mail_open", IconClosed = "ui/x1/icon_mail_closed", Dot = "ui/x1/badge_dot_red";
            public const string Stamp = "unclassified/stamp_claimed";
            public static readonly Rect Icon = new Rect(8, 7.5f, 35, 33);
            public static readonly Rect DotRect = new Rect(33, 4, 12, 12);
            public static readonly Rect Title = new Rect(51.4f, 6, 200, 20);
            public static readonly Rect From = new Rect(51.4f, 24, 120, 18);
            public const float TimeX = 172, TimeClaimedX = 106, TimeY = 24, TimeW = 120, TimeH = 18;
            public static readonly Rect StampRect = new Rect(233, 9, 57, 25);
            public const float StampAngle = 8;
            public static readonly Rect Gift = new Rect(232, 6, 60, 18);
            public const float TitleSize = 14, SmallSize = 13;
        }

        // docs/app/hud-windows.md#bảng-vật-phẩm-màu-và-bố-cục-theo-code-3011
        public static class Content
        {
            public static readonly Rect Title = new Rect(14, 10, 310, 22);
            public static readonly Rect From = new Rect(14, 34, 310, 18);
            public static readonly Rect Body = new Rect(14, 58, 310, 150);
            public static readonly Rect Claimed = new Rect(14, 200, 310, 20);
            public const float TitleSize = 16, TextSize = 14;
            public const int MaxGifts = 6;
            public const float GiftX = 14, GiftStep = 50, GiftY = 236, GiftSize = 48;
            public const float ClaimedAlpha = 0.4f;
        }
    }
}
