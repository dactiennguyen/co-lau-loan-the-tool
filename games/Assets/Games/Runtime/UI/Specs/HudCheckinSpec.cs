using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs
    public static class HudCheckinSpec
    {
        // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs
        public static class Window
        {
            public static readonly Rect Box = new Rect(18, 9, 1045, 480);
            public const string Frame = "ui/gift_frame";
            public static readonly Vector4 FrameSlice = new Vector4(40, 40, 40, 40);
            public static readonly Rect FrameRect = new Rect(-5, 35, 927, 445);
            public const string Plate = "ui/gift_title_plum";
            public static readonly Rect PlateRect = new Rect(286.7f, -3.9f, 352.4f, 77.8f);
            public static readonly Rect Title = new Rect(0, 9.2f, 352.4f, 40);
            public const float TitleSize = 18;
            public const string Close = "ui/gift_btn_close";
            public static readonly Rect CloseRect = new Rect(911, 18.8f, 33.4f, 33.2f);
            public static readonly Rect Page = new Rect(0, 0, 922, 480);
            public const int TabCount = 6, CheckinTab = 3;
            public static readonly string[] TabIcons =
            {
                "ui/gift_ic_tri_an", "ui/gift_ic_tri_an", "ui/gift_ic_mua_chung", "ui/gift_ic_diem_danh", "ui/gift_ic_ma_qua", "ui/gift_ic_tri_an",
            };
            public const string Tab = "ui/gift_tab", TabOn = "ui/gift_tab_on";
            public const float TabX = 922, TabY = 48.8f, TabStep = 71, TabW = 122.6f, TabH = 62;
            public static readonly Rect TabIcon = new Rect(42, 2, 34, 34);
            public static readonly Rect TabLabel = new Rect(10.5f, 36, 100, 20);
            public const float TabLabelSize = 14;
            public const string Dot = "ui/x1/badge_dot_red";
            public static readonly Rect DotRect = new Rect(1027, 46, 12, 12);
        }

        public const string Trough = "ui/gift_trough";
        public static readonly Vector4 TroughSlice = new Vector4(24, 24, 24, 24);
        public static readonly Rect TroughRect = new Rect(22.3f, 68.8f, 878.7f, 344.2f);
        public const string TodayLabel = "ui/gift_label_gold";
        public static readonly Rect Today = new Rect(350, 83, 230, 28);
        public static readonly Rect TodayText = new Rect(0, 0, 230, 28);
        public const string CardDone = "ui/gift_card_done", CardOn = "ui/gift_card_on";
        public static readonly Rect DayCard = new Rect(51.4f, 124.5f, 126, 176);
        public static readonly Rect Day = new Rect(64.4f, 136, 100, 20);
        public const string Chest = "unclassified/checkin_chest";
        public static readonly Rect ChestRect = new Rect(87, 186, 55, 53);
        public static readonly Rect Can = new Rect(450, 128, 200, 20);
        public const float TitleSize = 16, CanSize = 14;
        public const string Button = "ui/btn_yellow", ButtonDisabled = "ui/btn_yellow_disabled";
        public static readonly Rect ButtonRect = new Rect(394.5f, 360, 138.8f, 33.6f);
        public static readonly Rect Month = new Rect(22.3f, 435, 878.7f, 44);
        public static readonly Rect MonthLabel = new Rect(38, 440, 200, 22);
    }
}
