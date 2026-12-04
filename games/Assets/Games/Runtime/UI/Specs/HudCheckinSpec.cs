using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs: số đo chép từ HudPanels.cs cũ, nay dùng ở WelfareWindow.cs, WelfarePortraitTabs.cs
    public static class HudCheckinSpec
    {
        // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs: số đo chép từ HudPanels.cs cũ, nay dùng ở WelfareWindow.cs, WelfarePortraitTabs.cs
        public static class Window
        {
            public static readonly Rect Box = new Rect(18, 9, 1045, 480);
            public static readonly Rect FrameRect = new Rect(-5, 35, 927, 445);
            public static readonly Rect PlateRect = new Rect(286.7f, -3.9f, 352.4f, 77.8f);
            public static readonly Rect Title = new Rect(0, 9.2f, 352.4f, 40);
            public const float TitleSize = 18;
            public static readonly Rect CloseRect = new Rect(911, 18.8f, 33.4f, 33.2f);
            public static readonly Rect Page = new Rect(0, 0, 922, 480);
            public const int TabCount = 6, CheckinTab = 3, FirstChargeTab = 5;
            public static readonly string[] TabIcons =
            {
                "ui/gift_ic_tri_an", "ui/gift_ic_tri_an", "ui/gift_ic_mua_chung", "ui/gift_ic_diem_danh", HudWelfareSpec.Giftcode.Ticket, "ui/gift_ic_tri_an",
            };
            public const string Tab = "ui/gift_tab", TabOn = "ui/gift_tab_on";
            public const float TabX = 922, TabY = 48.8f, TabStep = 71, TabW = 122.6f, TabH = 62;
            public static readonly Rect TabIcon = new Rect(42, 2, 34, 34);
            public static readonly Rect TabLabel = new Rect(10.5f, 36, 100, 20);
            public const float TabLabelSize = 14;
            public static readonly Rect DotRect = new Rect(1027, 46, 12, 12);
        }

        public static readonly Rect TroughRect = new Rect(22.3f, 68.8f, 878.7f, 344.2f);
        public static readonly Rect Today = new Rect(350, 83, 230, 28);
        public static readonly Rect TodayText = new Rect(0, 0, 230, 28);
        public static readonly Rect DayCard = new Rect(51.4f, 124.5f, 126, 176);
        public static readonly Rect Day = new Rect(64.4f, 136, 100, 20);
        public const string Chest = "unclassified/checkin_chest";
        public static readonly Rect ChestRect = new Rect(87, 186, 55, 53);
        public static readonly Rect Can = new Rect(450, 128, 200, 20);
        public const float TitleSize = 16, CanSize = 14;
        public const string ButtonDisabled = "ui/btn_yellow_disabled";
        public static readonly Rect ButtonRect = new Rect(394.5f, 360, 138.8f, 33.6f);
        public static readonly Rect Month = new Rect(22.3f, 435, 878.7f, 44);
        public static readonly Rect MonthLabel = new Rect(38, 440, 200, 22);

        // docs/remake/portrait-mode.md#phúc-lợi: trang Điểm danh com.g.g.sql khi dọc, giả lập 04/12 (1.1.2, rộng 456): sql.a(F) 0x2f34330
        // (3 khối, cao 1020 = Frida P-welfare sqj), sql.draw 0x2f3c6c8 → b(Batch, sqbe) quà hôm nay, a(Batch) mốc tháng, a(Batch, sqbe) lịch.
        // Toạ độ trong nội dung cuộn, y xuống. Chữ: neo 1 = giữa (x, y), neo 8 = trái, giữa dọc ở y. Nhãn vàng sqd.a10 0x2edcfa0: ảnh
        // sqd.B (gift_label_gold, viền 24/24/0/0) cao 32, chữ sqey.r màu sqd.a giữa (x + w/2, y + 16). Ô lịch sqd.a14 0x2ede8d8.
        public static class Portrait
        {
            public const float W = 456, ContentH = 1020;
            public static readonly Rect Today = new Rect(0, 0, 456, 352), Month = new Rect(0, 362, 456, 174), Calendar = new Rect(0, 546, 456, 474);
            public const float LabelW = 230, LabelH = 32, LabelInset = 12;
            public static readonly Vector4 LabelSlice = new Vector4(24, 24, 0, 0), TroughSlice = new Vector4(24, 24, 24, 24);

            public static readonly Rect DayCard = new Rect(30, 54, 132, 182);
            public const float DayTextMid = 78.33f;
            public static readonly Rect Chest = new Rect(65, 112, 62, 60);
            public static readonly Vector2 Can = new Vector2(314, 68);
            public const float CellX = 182, CellY = 82, CellStepX = 54, CellStepY = 92, CellSize = 48;
            public static readonly Rect Button = new Rect(157, 291, 142, 36);

            public static readonly Vector2 MonthTitle = new Vector2(20, 384);
            public static readonly Rect Bar = new Rect(30, 474, 400, 26);
            public const float FillInset = 3, FillH = 20, BarTextMid = 484;
            public static readonly Vector4 BarSlice = new Vector4(14, 14, 0, 0), FillSlice = new Vector4(10, 10, 0, 0);
            public const string BarTrack = "ui/gift_bar_track", BarFill = "ui/gift_bar_fill";
            public const float ChestScale = 0.8f, ChestBottom = 470, ChestRightPad = 8, MarkMid = 514;
            public const string ChestSmall = "unclassified/checkin_chest", ChestBig = "unclassified/checkin_chest_big";
            public static readonly Vector2 ChestSmallSize = new Vector2(62, 60), ChestBigSize = new Vector2(74, 63);

            public const float WeekX = 48, WeekMid = 614, DayX = 21, DayY = 630, DayStep = 60, DaySize = 54;
            public const float DayTextDx = 6, DayTextDy = 11, CheckDx = 20, CheckSize = 30;
            public const string CellArt = "ui/gift_cal_cell", MissedArt = "ui/gift_cal_missed", TodayArt = "ui/gift_cal_today", Check = "unclassified/cal_check";
            public static readonly Vector4 CellSlice = new Vector4(12, 12, 12, 12);
            public static readonly Vector2 Summary = new Vector2(21, 1004);

            /// <summary>Hộp rương mốc <paramref name="days"/>/<paramref name="goal"/>: tâm theo tỉ lệ trên thanh, ảnh × 0,8 đáy 470, không vượt mép thanh + 8.</summary>
            public static Rect ChestAt(int days, int goal, bool big)
            {
                Vector2 size = (big ? ChestBigSize : ChestSmallSize) * ChestScale;
                float cx = Bar.x + Bar.width * days / goal;
                float x = Mathf.Min(cx - size.x / 2, Bar.x + Bar.width + ChestRightPad - size.x);
                return new Rect(x, ChestBottom - size.y, size.x, size.y);
            }
        }
    }
}
