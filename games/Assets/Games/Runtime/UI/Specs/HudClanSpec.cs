using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#sứ-quân-comgpsqi
    public static class HudClanSpec
    {
        public static readonly Rect Box = new Rect(274, 16, 520, 462);
        public static readonly Rect Page = new Rect(0, 0, 520, 462);
        public const float L = 24, W = 472;
        public const int TabX = 24, TabStep = 118;
        public const float TabY = 46, TabW = 116, TabH = 32;
        /// <summary>Hàng tab cuộn ngang khi có 5 tab (Chủ soái: ảnh <c>sq1.png</c>, <c>sq-donxin.png</c> thấy tab thứ 5 bị cắt ở mép phải).</summary>
        public const float TabGap = TabStep - TabW;
        /// <summary>"Đang tải..." khi chưa nhận Mine.</summary>
        public static readonly Rect Loading = new Rect(24, 200, 472, 24);

        /// <summary>
        /// Hàng 4 nút dưới cùng của Tổng quan (Chủ soái: Góp, Nâng cấp, Cáo thị, Giải tán) và tab Thành viên (Mời, Đổi chức, Nhường,
        /// Trục xuất) [Đo ảnh <c>sq1.png</c>, <c>sq-thanhvien.png</c>: x 31 / 147,7 / 265,3 / 384,3, rộng 104,6, y 385, cao 36]. Số nút
        /// khác 4 (và khác 2 của Tổng quan) căn giữa cùng bề rộng, cùng khoảng cách [chưa REA vị trí].
        /// </summary>
        public static class Buttons
        {
            public const float W = 105, Gap = 13, Y = 385, H = 36;

            public static float X(int index, int count) => (Box.width - (count * W + (count - 1) * Gap)) / 2 + index * (W + Gap);
        }
        public const string TagPrefix = "ui/sq_tag_", BannerPrefix = "ui/sq_banner_", GoalPrefix = "ui/sq_goal_", RolePrefix = "ui/sq_role_";
        public const int MaxFlag = 7, MinGoalIcon = 1, MaxGoalIcon = 3;

        // docs/app/hud-windows.md#sứ-quân-comgpsqi
        public static class List
        {
            public const int SearchMax = 20;
            public const float SearchY = 50, SearchH = 34, SearchPad = 100, FindW = 92;
            public static readonly Rect Panel = new Rect(20, 92, 480, 290);
            public static readonly Rect Rows = new Rect(20, 94, 480, 286);
            public const float EmptyY = 130, EmptyH = 22;
            public const float RowH = 70, RowX = 4, RowTop = 8, RowGap = 6;
            public const float FlagX = 12, FlagW = 29, FlagH = 36;
            public static readonly Rect Name = new Rect(52, 5, 260, 22);
            public static readonly Rect Info = new Rect(52, 27, 260, 20);
            public static readonly Rect Leader = new Rect(52, 46, 260, 18);
            public const float JoinRight = 100, JoinW = 90, JoinH = 34, JoinSize = 16;
            public const float MinContentH = 286, ContentPad = 10;
            public const float BottomY = 396, NavSize = 40, PageDx = 44, PageW = 102, NextDx = 150;
            /// <summary>Có dòng "Bạn vừa rời sứ quân, còn chờ …": danh sách ngắn lại, dòng nằm dưới [chưa REA vị trí].</summary>
            public const float WaitShrink = 24;
            public static readonly Rect Wait = new Rect(24, 360, 472, 22);
            /// <summary>Danh sách chưa tải / trống.</summary>
            public static readonly Rect Message = new Rect(0, 120, 480, 22);
            public const float ZonesRight = 252, ZonesW = 110, CreateRight = 134, CreateW = 134, BottomH = 40;
        }

        // docs/app/hud-windows.md#sứ-quân-comgpsqi
        public static class Overview
        {
            public static readonly Rect Banner = new Rect(28, 88, 64, 80);
            public static readonly Rect Name = new Rect(106, 89, 386, 22);
            public static readonly Rect Level = new Rect(106, 111, 386, 20);
            public static readonly Rect Leader = new Rect(106, 131, 386, 20);
            /// <summary>"Thiếu lương s tuần" / "Giải tán sau …" (dòng 4 của <c>sqi.p19</c>) [chưa REA vị trí, màu].</summary>
            public static readonly Rect Status = new Rect(106, 151, 386, 20);
            public const string Prestige = "ui/sq_icon_prestige", Fund = "ui/sq_icon_fund", Merit = "ui/sq_icon_merit";
            public const int RowTop = 176, RowStep = 30;
            public const float IconX = 31, IconDy = 3, IconSize = 24;
            public const float LabelX = 63, LabelW = 126, TextDy = 5, TextH = 20;
            public const float TroughX = 189, TroughDy = 8, TroughW = 150, TroughH = 14;
            public const float FillX = 190.5f, FillDy = 9.5f, FillW = 147, FillH = 11;
            public const float ValueX = 339, ValueW = 150;
            public static readonly Rect NoticeBox = new Rect(24, 306, 472, 74);
            public static readonly Rect Notice = new Rect(34, 333, 452, 22);
            public static readonly Rect Donate = new Rect(131, 384, 124, 40);
            public static readonly Rect Leave = new Rect(265, 384, 124, 40);
        }

        /// <summary>
        /// Tab Đơn xin (Thống lĩnh trở lên) [Đo ảnh <c>sq-donxin.png</c>, khung 685 px + 2,16 px/đơn vị]: bảng (20,8; 84,9) 477,8 × 266,
        /// thẻ 417,6 × 47,7 từ (31; 20) trong bảng, bước 56; tên đậm 18, dòng "Cấp X, N giờ trước" 16 xám; Duyệt xanh lá, Từ chối xám
        /// 93 × 30,6; chân "Đơn quá 48 giờ tự mất." tâm y 366,8; nút "Cách nhận người" xanh (151,4; 384) 216,7 × 36,6.
        /// </summary>
        public static class Applications
        {
            public static readonly Rect List = new Rect(20, 85, 480, 266);
            public const int RowTop = 20, RowStep = 56, ContentPad = 20, MinContentH = 266;
            public const float RowX = 31, RowW = 418, RowH = 48;
            public static readonly Rect Name = new Rect(8, 4, 200, 22);
            public static readonly Rect Info = new Rect(8, 25, 200, 20);
            public const float ApproveX = 211, RejectX = 315, ButtonY = 8, ButtonW = 93, ButtonH = 31, ButtonFont = 16;
            public static readonly Rect Empty = new Rect(0, 110, 480, 22);
            public static readonly Rect Footer = new Rect(0, 356, 520, 22);
            public static readonly Rect Admission = new Rect(151, 384, 217, 37);
        }

        /// <summary>
        /// Hộp của bảng Sứ quân (Lập sứ quân, Mời, Đổi chức, Giải tán, Cáo thị, Góp, Cách nhận người, Lời mời): khung <c>sqbb</c> chung như
        /// hộp Khiêu chiến (<see cref="HudDuelSpec"/>: <c>BattleDialogLayout.Box</c> + <c>BagDialog.Shell</c>, hàng trống 12 dưới cùng).
        /// Bố cục từng hộp chưa REA: chữ, ô nhập, hàng chọn xếp dọc rộng 364 giữa nội dung 420 [chưa REA vị trí].
        /// </summary>
        public static class Dialog
        {
            public const float Width = 420, BodyW = 364, Top = 14, Gap = 10, TextFont = 16, TextLine = 18;
            public const float FieldH = 36, ChoiceH = 32, CheckArt = 26;
            public const int NameMax = 30, InviteMax = 20, DonateMax = 9, MinLevelMax = 3;
            public const float LevelLabelW = 120, LevelFieldW = 100;
            /// <summary>Ô cờ của hộp Lập sứ quân: 8 ô 44 × 48, cờ 29 × 36 giữa ô, ô đang chọn nền <c>row_card_selected</c>.</summary>
            public const float FlagCell = 44, FlagCellH = 48, FlagW = 29, FlagH = 36;
            public const float ButtonW = 130, ButtonH = 40, ButtonGap = 16, ButtonTop = 16, ButtonFont = 16, Spacer = 12;
        }

        // docs/app/hud-windows.md#sứ-quân-comgpsqi
        public static class Activity
        {
            public static readonly Rect Body = new Rect(20, 80, 480, 350);
            public const float BoxX = 4, ActH = 60;
            public const float IconX = 14, IconDy = 6, IconSize = 48;
            public const float TextX = 72, TextW = 394, TitleDy = 11, TitleH = 22, SubDy = 33, SubH = 18;
            public const string Raid = "ui/sq_act_raid", Boss = "ui/sq_act_boss";
            public const float RaidY = 6, BossY = 72, WarY = 138;
            public static readonly Rect View = new Rect(376, 151, 90, 34);
            public const float StatusY = 206, StatusH = 53;
            public static readonly Rect StatusTitle = new Rect(16, 214, 448, 20);
            public static readonly Rect StatusSub = new Rect(16, 234, 448, 18);
            /// <summary>Thẻ lượt đang diễn ra (<c>sqar.a6</c>): dòng đầu ở <see cref="StatusTitle"/>, rồi Khởi binh, Còn, ải, trận của mình, lời
            /// vào ải, mỗi dòng cách <see cref="StatusLineStep"/>; thẻ cao <see cref="StatusRunningH"/>, mục tiêu tuần dời xuống phần cao thêm.
            /// Vị trí là của project (game gốc dựng bằng Table, chưa đo khoảng cách).</summary>
            public const float StatusLineX = 16, StatusLineW = 448, StatusLineTop = 234, StatusLineStep = 19, StatusLineH = 18;
            public const float StatusRunningH = 128;
            public static readonly Rect GoalsTitle = new Rect(4, 271, 472, 20);
            public const float GoalTop = 297, GoalStep = 50, GoalH = 46;
            public const float GoalIconX = 14, GoalIconDy = 9, GoalIconSize = 28;
            public const float GoalTextX = 52, GoalTextW = 264, GoalNameDy = 5, GoalNameH = 20, GoalMineDy = 25, GoalMineH = 18;
            public const float GoalBarX = 316, GoalBarW = 150, GoalDoneDy = 8, GoalDoneH = 18;
            public const float GoalTroughDy = 26, GoalTroughH = 14;
            public const float GoalFillX = 317, GoalFillDy = 27, GoalFillW = 148, GoalFillH = 12;
            public const float MinContentH = 350, ContentPad = 4;
        }

        // docs/app/hud-windows.md#sứ-quân-comgpsqi
        public static class Members
        {
            public static readonly Rect HeadName = new Rect(43, 85, 196, 20);
            public static readonly Rect HeadLevel = new Rect(239, 85, 46, 20);
            public static readonly Rect HeadRole = new Rect(285, 85, 96, 20);
            public static readonly Rect HeadMerit = new Rect(381, 85, 92, 20);
            public static readonly Rect List = new Rect(20, 108, 480, 266);
            public const int RowTop = 20, RowStep = 46, ContentPad = 26, MinContentH = 266;
            public const float RowX = 24, RowW = 432, RowH = 40;
            public const float DotX = 34, DotDy = 13, DotW = 14, DotH = 15;
            public const int RoleLeader = 4, RoleElite = 1, RoleNone = 0;
            public const float RoleX = 54, TextDy = 10, IconSize = 20, TextH = 20;
            public const float NameX = 80, NameW = 150, LevelX = 230, LevelW = 46, RoleNameX = 276, RoleNameW = 96;
            public const float MeritIconX = 376, MeritX = 396, MeritW = 50;
        }

        // docs/app/hud-windows.md#sứ-quân-comgpsqi
        public static class Log
        {
            public static readonly Rect List = new Rect(20, 84, 480, 342);
            public static readonly Rect Empty = new Rect(0, 160, 480, 22);
            public const int RowTop = 20, RowStep = 53, ContentPad = 26, MinContentH = 342;
            public const float RowX = 16, RowW = 448, RowH = 47;
            public const float TextX = 26, TextW = 428, TimeDy = 5, TimeH = 18, TextDy = 22, TextH = 20;
        }

        /// <summary>
        /// Bảng Tranh hùng 12 châu (<c>com.g.r.sqb extends sqbb</c>, jadx + trace JNI <c>sqb.a(sqa, sqb, I)</c> / <c>sqb.h()</c>): nội dung rộng
        /// <c>sqi.c</c> = 480, bảng canh trên; hàng đầu <c>sqcx</c> 472 × 46 padTop 2; danh sách <c>sqcb</c> 480 × (<c>sqi.d</c> 386 − 236 = 150)
        /// padTop 4; ô chi tiết ScrollPane <c>inventory-no-bar</c> (nền <c>panel_list</c>, lề 14) 472 × 126 padTop 4; hàng nút cao 40 padTop 6
        /// padBottom 4; <c>sqbb</c> thêm hàng trống 12. Toạ độ trong nội dung, gốc trên trái, y xuống.
        /// </summary>
        public static class Siege
        {
            public const float W = 480, ContentH = 382, Spacer = 12;
            /// <summary>Hàng đầu: dòng lịch regular14 <c>sqcj.c</c> (17) + dòng trạng thái chelthm16 <c>sqcj.a</c> (20), khối 37 canh giữa trong 46.</summary>
            public const float HeadX = 4, HeadW = 472, HeadY = 2, HeadH = 46, HeadLine1H = 17, HeadLine2H = 20;
            /// <summary>Danh sách <c>sqcb</c> (nền <c>panel_list</c>); vùng cuộn trừ lề 14 trên, dưới như bảng Hậu cần.</summary>
            public static readonly Rect List = new Rect(0, 52, 480, 150);
            public static readonly Rect Rows = new Rect(0, 66, 480, 122);
            /// <summary>Hàng <c>sqce</c>: pad (4, 10, 4, 10), cao 42 + 8, padLeft/Right 16, padBottom 6 trong <c>sqcb</c> (padTop 6).</summary>
            public const int RowTop = 6, RowStep = 56, ContentPad = 12, MinContentH = 122;
            public const float RowX = 16, RowW = 448, RowH = 50;
            /// <summary>Ô chữ trái <c>sqcx(8, f − 172)</c> = 308 × 42: tên chelthm16 <c>sqcj.a</c> (20) + "Cấp …" regular14 <c>sqcj.c</c> (17).</summary>
            public const float LeftX = 10, LeftW = 308, CellY = 4, CellH = 42, NameH = 20, InfoH = 17;
            /// <summary>Ô chữ phải <c>sqcx(16, 120)</c> canh phải: "Khởi binh: f" regular14 <c>sqcj.b</c> + trạng thái regular14 <c>sqcj.f</c>.</summary>
            public const float RightX = 318, RightW = 120, RightLineH = 17;
            /// <summary>"Đang tải..." / "Chưa tải được thông tin châu." giữa danh sách [project đặt vị trí].</summary>
            public static readonly Rect Empty = new Rect(0, 50, 480, 22);
            /// <summary>Ô chi tiết: nền 472 × 126; vùng cuộn trừ lề 14 trên, dưới; bảng con pad (6, 12, 6, 12) trong lề 14 của nền.</summary>
            public static readonly Rect Detail = new Rect(4, 206, 472, 126);
            public static readonly Rect DetailRows = new Rect(4, 220, 472, 98);
            public const float DetailTextX = 26, DetailTextTop = 6, DetailTextW = 420, DetailTitleH = 20, DetailLineH = 17, DetailPad = 6;
            /// <summary>Hàng nút: nút <c>sqcj.a(chữ, kiểu, sqd)</c> size 200 × 40 giữa hàng; không có nút thì <c>sqcx(8, f − 8)</c> 472 × 40 chữ
            /// regular14 <c>sqcj.e</c>.</summary>
            public const float ButtonRowY = 338, ButtonW = 200, ButtonH = 40, ButtonFont = 16;
            public static readonly Rect Reason = new Rect(4, 338, 472, 40);
        }

        /// <summary>Khi dọc (docs/remake/portrait-mode.md): <c>com.g.p.sqi</c> kế thừa <c>com.g.e.sqba</c>, <c>sqba.a(FF)</c> 0x2925b68 gọi
        /// <c>sqat.a(Window, Stage, khung)</c> 0x28f6634 (không cờ dọc); không hàm native nào của <c>sqi</c>/<c>sqba</c> đọc <c>sqo</c>/<c>squ</c>,
        /// nên khung giữ 520 × 462 (treewalk 30/11) và thu min(1, W/520) như khung Dialog dọc dùng chung.</summary>
        public static class Portrait
        {
            public const float W = 520, H = 462;
        }
    }
}
