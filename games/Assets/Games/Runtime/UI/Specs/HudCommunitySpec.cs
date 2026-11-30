using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#cộng-đồng
    public static class HudCommunitySpec
    {
        public const int Columns = 3;
        public const float BaseH = 200, RowStep = 96;
        public const float BoxX = 305, BoxRaise = 3, BoxW = 458;
        public const float FirstCenterX = 105, CellW = 124, CellH = 90, FirstY = 73.5f;
        public static readonly Rect Icon = new Rect(30.5f, -1.5f, 63, 63);
        public const float LabelSize = 14;
        public static readonly Rect Label = new Rect(-20, 64, 164, 20);

        public const int TypeFanpage = 1, TypeGroup = 2, TypeZalo = 3;
        public const string FanpageIcon = "ui/x1/icon_fb_page", GroupIcon = "ui/x1/icon_fb_group", ZaloIcon = "ui/x1/icon_zalo",
            OtherIcon = "ui/x1/icon_social";
    }
}
