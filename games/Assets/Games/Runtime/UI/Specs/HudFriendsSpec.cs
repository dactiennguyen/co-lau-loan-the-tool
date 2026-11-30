using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#bạn-bè-comgesqbe
    public static class HudFriendsSpec
    {
        public static readonly Rect Box = new Rect(300, 70, 468, 354);
        public const float ListX = 20, ListY = 44, ListW = 428, ListH = 290;
        public static readonly Rect Empty = new Rect(14, 14, 400, 262);

        // docs/app/hud-windows.md#bạn-bè-comgesqbe
        public static class Row
        {
            public const float Height = 46, Top = 14, X = 14, W = 400;
            public const float TextX = 24, TextW = 340, NameH = 22, LevelDy = 22, LevelH = 20;
            public const float DotX = 389.5f, DotDy = 15.5f, DotSize = 13;
            public const float ContentPad = 28;
        }

        // docs/app/hud-windows.md#bạn-bè-comgesqbe
        public static class Popup
        {
            public const float Right = 230, Drop = 40, MinY = 40, BottomPad = 110, W = 200, H = 104;
            public const string Panel = "ui/popup_panel";
            public static readonly Vector4 Slice = new Vector4(20, 20, 20, 20);
            public const string Item = "ui/popup_item_normal";
            public const float ItemX = 8, ItemW = 184, ItemH = 44, ItemSize = 15;
            public const float ChatY = 8, DeleteY = 52;
        }
    }
}
