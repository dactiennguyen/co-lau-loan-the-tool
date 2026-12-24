using System.Collections.Generic;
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
            public static readonly Rect Page = new Rect(0, 0, 922, 480);
            /// <summary>Ảnh tab theo <see cref="Screens.WelfareTab"/> (Online, Điểm danh, Giftcode, Mốc nạp, Mốc tiêu, Giới thiệu, Nạp đầu). Ảnh icon tab của game gốc
            /// chưa đọc được (docs/app/hud-windows.md, mục còn mở); project đặt 05/12 (người dùng chọn): dùng nguyên nút gốc của HUD
            /// (quà đỏ = nút Nạp đầu, lịch 7 = nút Phúc lợi, phong thư = Hòm thư) thay bộ <c>gift_ic_*</c> vẽ AI.</summary>
            public const string GiftIcon = "ui/x1/icon_quick_first_charge", CalendarIcon = "ui/x1/icon_quick_welfare";
            /// <summary>Tab Mốc nạp: rương gốc <c>i-chest-1</c> đựng Kim (design/icon-art/jobs/ruong_kim_goc.txt, người dùng chọn).</summary>
            public const string TopupIcon = "unclassified/i-topup-chest";
            public static readonly IReadOnlyList<string> TabIcons = new[]
            {
                GiftIcon, CalendarIcon, HudWelfareSpec.Giftcode.Ticket, TopupIcon, HudCommonSpec.Gold, HudFrameSpec.Menu.Friends, GiftIcon,
            };
            public const float TabX = 922, TabY = 48.8f, TabW = 122.6f, TabH = 62;
            public static readonly Rect TabIcon = new Rect(42, 2, 34, 34);
            public static readonly Rect TabLabel = new Rect(10.5f, 36, 100, 20);
            public const float TabLabelSize = 14;

            /// <summary>Cột tab bên phải khi ngang, project đặt 16/12 (người dùng chọn): ô phẳng, icon trái chữ phải. Ô vẽ
            /// dưới khung và luồn vào 12 (mép phải khung ở 922), nên phần thấy được không có viền và bo góc ở bên trái.
            /// Khi dọc là lưới tab của game gốc (<see cref="HudWelfareSpec.Portrait"/>).</summary>
            public static class Side
            {
                public const string Normal = HudCommonSpec.RowCard, Active = HudCommonSpec.RowCardSelected;
                public const float X = 910, Y = 50, Step = 52, W = 122, H = 44;
                public const float LabelSize = 13;
                public static readonly Rect Icon = new Rect(18, 9, 26, 26), Label = new Rect(48, 0, 70, 44), Dot = new Rect(106, 3, 12, 12);
            }
            // project đặt 05/12: khung xanh ui/x1 thay bộ gift_* (người dùng chọn). Dải xanh trên của khung (≈ 36) nằm ngay trên vùng
            // cuộn của trang (y 46, HudWelfareSpec.Scroll) để nội dung cuộn không trượt lên dải; mép trái, phải, đáy như khung gift cũ.
            public static readonly Rect FrameRect = new Rect(-5, 10, 927, 470);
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
        public static readonly Rect MonthLabel = new Rect(38, 440, 200, 22);

        // docs/remake/portrait-mode.md#phúc-lợi: trang Điểm danh com.g.g.sql khi dọc, giả lập 04/12 (1.1.2, rộng 456): sql.a(F) 0x2f34330
        // (3 khối, cao 1020 = Frida P-welfare sqj), sql.draw 0x2f3c6c8 → b(Batch, sqbe) quà hôm nay, a(Batch) mốc tháng, a(Batch, sqbe) lịch.
        // Toạ độ trong nội dung cuộn, y xuống. Chữ: neo 1 = giữa (x, y), neo 8 = trái, giữa dọc ở y. Nhãn vàng sqd.a10 0x2edcfa0: ảnh
        // sqd.B (gift_label_gold; bản làm lại vẽ HudWelfareSpec.Frames.HeaderGold) cao 32, chữ sqey.r màu sqd.a giữa (x + w/2, y + 16). Ô lịch sqd.a14 0x2ede8d8.
        public static class Portrait
        {
            public const float W = 456, ContentH = 1020;
            public static readonly Rect Today = new Rect(0, 0, 456, 352), Month = new Rect(0, 362, 456, 174), Calendar = new Rect(0, 546, 456, 474);
            public const float LabelW = 230, LabelH = 32, LabelInset = 12;

            public static readonly Rect DayCard = new Rect(30, 54, 132, 182);
            public const float DayTextMid = 78.33f;
            public static readonly Rect Chest = new Rect(65, 112, 62, 60);
            public static readonly Vector2 Can = new Vector2(314, 68);
            public const float CellX = 182, CellY = 82, CellStepX = 54, CellStepY = 92, CellSize = 48;
            public static readonly Rect Button = new Rect(157, 291, 142, 36);

            public static readonly Vector2 MonthTitle = new Vector2(20, 384);
            public static readonly Rect Bar = new Rect(30, 474, 400, 26);
            public const float FillInset = 3, FillH = 20, BarTextMid = 484;
            public const float ChestScale = 0.8f, ChestBottom = 470, ChestRightPad = 8, MarkMid = 514;
            public const string ChestSmall = "unclassified/checkin_chest", ChestBig = "unclassified/checkin_chest_big";
            public static readonly Vector2 ChestSmallSize = new Vector2(62, 60), ChestBigSize = new Vector2(74, 63);

            public const float WeekX = 48, WeekMid = 614, DayX = 21, DayY = 630, DayStep = 60, DaySize = 54;
            public const float DayTextDx = 6, DayTextDy = 11, CheckDx = 20, CheckSize = 30;
            public const string Check = "unclassified/cal_check";
            public static readonly Vector2 Summary = new Vector2(21, 1004);

            /// <summary>Hộp rương mốc <paramref name="days"/>/<paramref name="goal"/>: tâm theo tỉ lệ trên thanh, ảnh × 0,8 đáy 470, không vượt mép thanh + 8.</summary>
            public static Rect ChestAt(int days, int goal, bool big) => ChestAt(Bar, ChestBottom, days, goal, big);

            /// <summary>Như <see cref="ChestAt(int, int, bool)"/> với thanh <paramref name="bar"/> và đáy rương <paramref name="bottom"/> khác (trang ngang).</summary>
            public static Rect ChestAt(Rect bar, float bottom, int days, int goal, bool big)
            {
                Vector2 size = (big ? ChestBigSize : ChestSmallSize) * ChestScale;
                float cx = bar.x + bar.width * days / goal;
                float x = Mathf.Min(cx - size.x / 2, bar.x + bar.width + ChestRightPad - size.x);
                return new Rect(x, bottom - size.y, size.x, size.y);
            }
        }

        /// <summary>
        /// Khung mốc tháng, thanh tiến độ, rương mốc và ô lịch của trang Điểm danh khi ngang. Game gốc ngang chỉ mới đo được chữ (Frida,
        /// <see cref="HudWelfareSpec.Calendar"/>); khung và ô còn mở (docs/app/hud-windows.md). Bản làm lại dùng cùng ảnh và khoảng cách của
        /// trang dọc (<see cref="Portrait"/>, đọc từ <c>sql.draw</c>), đặt theo chữ ngang: chữ ngang khớp đúng các khoảng của trang dọc
        /// (thứ ở tâm ô, giữa dọc trên ô 16; số ngày lùi 6, 11 trong ô; chữ thanh giữa dọc ở thanh + 10, chữ mốc ở đáy thanh + 14; chữ
        /// "7 / 14 / 21 ngày" ở 1/4, 2/4, 3/4 thanh, "28 ngày" ở tâm rương lớn kẹp mép). Từ đó ra thanh x 48,5 rộng 836, ô đầu (257,5; 700).
        /// </summary>
        public static class Landscape
        {
            public static readonly Rect Month = new Rect(22.3f, 435, 878.7f, 171);
            public static readonly Rect Bar = new Rect(48.5f, 544, 836, 26);
            public const float ChestBottom = 540;
            public static readonly Rect Calendar = new Rect(22.3f, 615, 878.7f, 475);
            /// <summary>Nhãn vàng "Tháng m / yyyy": rộng như "Quà hôm nay" ngang (<see cref="Today"/>), giữa ở chữ tiêu đề (464,5; 643).</summary>
            public static readonly Rect Plate = new Rect(349.5f, 629, 230, 28);
            public const float DayX = 257.5f, DayY = 700;

            public static Rect ChestAt(int days, int goal, bool big) => Portrait.ChestAt(Bar, ChestBottom, days, goal, big);
        }

        /// <summary>
        /// Chạm rương mốc tháng và hộp quà "Mốc N ngày" (docs/app/hud-windows.md#quà-mốc-tháng). Vùng chạm <c>sql.a(FF)Z</c> 0x2f51244:
        /// tâm rương − 36, đỉnh khối Mốc tháng + 42, 72 × 120. Hộp <c>com.g.e.sqaa</c> (khung <c>sqba</c>): dải quà <c>sqej</c> cao 48 padTop 20
        /// (ô 48 cách 50), chữ lb-regular-16 rộng 360 canh giữa padTop 12 padBottom 10, rồi hàng trống 12 của <c>sqba</c>.
        /// Gốc xếp mọi ô trên một hàng; bản làm lại xuống hàng sau <see cref="PerRow"/> ô vì admin cho tới 20 món một mốc.
        /// </summary>
        public static class Milestone
        {
            public const float HitW = 72, HitH = 120, HitDy = 42;
            public const float LabelW = 360, LabelH = 20, LabelSize = 16, LabelPadTop = 12, LabelPadBottom = 10, Spacer = 12;
            public const float StripTop = 20, Cell = 48, Step = 50;
            /// <summary>Số ô một hàng vừa bề rộng chữ <see cref="LabelW"/>.</summary>
            public const int PerRow = 7;
            /// <summary>Chữ "Đã nhận" <c>sqb.t</c>.</summary>
            public const uint ClaimedInk = 0x165526;

            /// <param name="chest">ô rương đã đặt; <paramref name="monthTop"/>: đỉnh khối Mốc tháng.</param>
            public static Rect Hit(Rect chest, float monthTop) => new Rect(chest.center.x - HitW / 2, monthTop + HitDy, HitW, HitH);

            /// <summary>Góc trên-trái ô quà thứ <paramref name="i"/> trong <paramref name="n"/> ô: mỗi hàng canh giữa, rộng số ô × 50 − 2
            /// (<c>sqej.getPrefWidth</c>).</summary>
            public static Vector2 CellAt(int i, int n)
            {
                int row = i / PerRow, inRow = Mathf.Min(PerRow, n - row * PerRow);
                return new Vector2((LabelW - (inRow * Step - (Step - Cell))) / 2 + Step * (i % PerRow), StripTop + Step * row);
            }

            /// <summary>Đỉnh dòng chữ dưới <paramref name="n"/> ô quà.</summary>
            public static float LabelTop(int n) => StripTop + Cell + Step * Mathf.Max(0, (n - 1) / PerRow) + LabelPadTop;

            public static float PaneH(int n) => LabelTop(n) + LabelH + LabelPadBottom + Spacer;
        }
    }
}
