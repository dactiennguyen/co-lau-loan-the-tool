using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
    public static class HudWelfareSpec
    {
        // docs/app/hud-windows.md#bảng-màu-nhóm-b
        public static class Colors
        {
            public static readonly Color DimIcon = new Color(0.55f, 0.55f, 0.55f, 1);
            public static readonly Color NoteBox = new Color(0.57f, 0.52f, 0.46f, 0.92f);
        }

        public const string Frame = "ui/gift_frame";
        public static readonly Vector4 FrameSlice = new Vector4(40, 40, 40, 40);
        public const string Close = "ui/gift_btn_close";
        public const string TitleOrange = "ui/gift_title_orange", TitlePlum = "ui/gift_title_plum";
        public const float TabShadowOffset = 1;

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class Button
        {
            public const string Yellow = "ui/btn_yellow", Red = "ui/btn_red", Plum = "ui/btn_plum";
            public static readonly Vector4 Slice = new Vector4(24, 24, 20, 20);
            public const float FontSize = 16;
        }

        public const int Million = 1000000, KiloFrom = 10000, Kilo = 1000;
        public static string MillionSuffix => L.T("common.number.million");
        public static string KiloSuffix => L.T("common.number.thousand");
        public const string MillionFormat = "0.#";

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class Cell
        {
            public const float Size = 47;
            public const float IconInset = 0.08f, IconScale = 0.84f;
            public const float QuantityInsetX = 2;
        }

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class Card
        {
            public const string Lock = "ui/gift_card_lock", Done = "ui/gift_card_done", On = "ui/gift_card_on", Off = "ui/gift_card_off";
            public const float LabelRatio = 0.122f, LabelSize = 16, LabelRise = 11, LabelH = 22;
            public const float GoldLabelPad = 6, GoldX = 8, GoldRise = 8, GoldW = 17, GoldH = 16;
            public const int CellsPerRow = 2;
            public const float CellStep = 52, CellGap = 5;
            public const float NoteRatio = 0.865f, NoteGap = 6, NoteH = 40, NoteSize = 14;
        }

        public static readonly Rect Scroll = new Rect(0, 46, 922, 428);

        // docs/remake/portrait-mode.md#phúc-lợi: khung com.g.g.sqf (lớp con sqc) khi dọc, giả lập 04/12 trên 1.1.2. sqf.d(FF) 0x2f0e1a0 đặt
        // k = 6, m = W − 12, l = 42, n = H − 48 (khung), t = min(340, W − 132) (tấm tên), y = (W − 36)/3 (bước cột), x = 86 (hàng tab đầu),
        // ScrollPane (22, 86 + 74·hàng + 6) rộng W − 44, cách đáy 26. sqf.c(Batch) 0x2f2062c vẽ: tab sqh.dN 112 × 68 ở (18 + c·y + (y − 112)/2,
        // 86 + 74·hàng), tab đang chọn sqh.dO (x − 6, y − 4) 124 × 76, icon 36 ở (x + 42, y + 5) (chọn: y + 2), chữ giữa (x + 56, y + 51);
        // tấm tên sqd.a9 0x2edc2f4: ảnh (k + (m − t)/2, 4) t × 80, chữ giữa (W/2, 38); nút đóng (k + m − 40, 24) 44 × 44.
        // sqf.b(Batch) 0x2f1fcc4: khung (k, l, m, n). 500 × 1068, 7 tab (1.2.0): ScrollPane (22, 314) 456 × 728 khớp Frida P-welfare.tw.log.
        public static class Portrait
        {
            public const float FrameX = 6, FrameTop = 42, FrameTrim = 12, FrameBottomTrim = 48;
            /// <summary>sqd.z = sql(gift_frame, 52, 52, 52, 52) (sqd clinit 0x2eee84c).</summary>
            public static readonly Vector4 FrameSlice = new Vector4(52, 52, 52, 52);
            public const float PlateMax = 340, PlateTrim = 132, PlateTop = 4, PlateH = 80, TitleMid = 38, TitleH = 40;
            public const float CloseInset = 40, CloseTop = 24, CloseSize = 44;
            public const int Columns = 3;
            public const float ColX = 18, ColTrim = 36;
            public const float TabTop = 86, TabStep = 74, TabW = 112, TabH = 68;
            public const float OnDx = -6, OnDy = -4, OnW = 124, OnH = 76;
            public const float IconDx = 42, IconDy = 5, IconOnDy = 2, IconSize = 36;
            public const float LabelDx = 56, LabelDy = 51, LabelW = 100, LabelH = 20;
            public const float DotRight = 20, DotDy = 2, DotSize = 18;
            public const float ScrollX = 22, ScrollTrim = 44, ScrollGap = 6, ScrollBottom = 26;

            public static float Pitch(float stageW) => (stageW - ColTrim) / Columns;
            public static int Rows(int tabs) => (tabs + Columns - 1) / Columns;
            public static Rect Frame(float stageW, float stageH) => new Rect(FrameX, FrameTop, stageW - FrameTrim, stageH - FrameBottomTrim);
            public static float PlateW(float stageW) => Mathf.Min(PlateMax, stageW - PlateTrim);
            public static Rect Plate(float stageW) => new Rect(FrameX + (stageW - FrameTrim - PlateW(stageW)) / 2, PlateTop, PlateW(stageW), PlateH);
            public static Rect Close(float stageW) => new Rect(FrameX + stageW - FrameTrim - CloseInset, CloseTop, CloseSize, CloseSize);

            /// <summary>Ô tab thứ <paramref name="i"/> (chưa chọn); tab đang chọn lấy <see cref="On"/>.</summary>
            public static Rect Tab(int i, float stageW)
            {
                float p = Pitch(stageW);
                return new Rect(ColX + (i % Columns) * p + (p - TabW) / 2, TabTop + (i / Columns) * TabStep, TabW, TabH);
            }

            public static Rect On(Rect tab) => new Rect(tab.x + OnDx, tab.y + OnDy, OnW, OnH);

            public static Rect View(int tabs, float stageW, float stageH)
            {
                float top = TabTop + Rows(tabs) * TabStep + ScrollGap;
                return new Rect(ScrollX, top, stageW - ScrollTrim, stageH - top - ScrollBottom);
            }
        }

        public const string Trough = "ui/gift_trough";
        public static readonly Vector4 TroughSlice = new Vector4(24, 24, 24, 24);
        public const float RowInset = 6;
        public const float FocusViewW = 877, FocusPad = 3;

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class Header
        {
            public const string Gold = "ui/gift_label_gold", Plum = "ui/gift_label_plum";
            public const float PlateX = 26.4f, PlateW = 161, PlateH = 30;
            public const float TextSize = 16;
            public const float ProgressX = 203, ProgressW = 400;
            public const float GoldGap = 3, GoldDy = 6, GoldW = 20, GoldH = 18, GoldAdvance = 26;
            public const float ExtraGap = 16, ExtraW = 300;
            public const float ButtonX = 762.6f, ButtonRise = 2.5f, ButtonW = 140.5f, ButtonH = 35;
        }

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class Checkin
        {
            public const int Rewards = 10, Columns = 5;
            public const float CellX = 414.5f, CellStepX = 55.6f, CellY = 152, CellStepY = 92, CellSize = 46;
            public const string TodayFrame = "ui/x1/slot_frame_gold";
            public static readonly Vector4 TodaySlice = new Vector4(6, 6, 6, 6);
            public const float TodayPad = 2, TodaySize = 50;
            public const float Height = 1100;
        }

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class Calendar
        {
            public const float TextW = 300, TextH = 20;
            public const float TitleSize = 16;
            public static readonly Vector2 Title = new Vector2(464.5f, 643);
            public const float TextSize = 14;
            public const float WeekX = 284.5f, WeekY = 684, Step = 60;
            public const float DayX = 263.5f, DayY = 711;
            public static readonly Vector2 Summary = new Vector2(257.5f, 1074);
            public static readonly Vector2 MonthBar = new Vector2(466.5f, 554);
            public const int MonthGoal = 28, MarkStep = 7;
            public static readonly float[] MarkX = { 257.5f, 466.5f, 675.5f, 862.5f };
            public const float MarkY = 584;
        }

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class Online
        {
            public const float ScrollH = 561;
            public const float LevelHeaderY = 28, OnlineHeaderY = 300.6f;
            public const float RowX = 19.8f, LevelRowY = 64.4f, OnlineRowY = 336.7f, RowW = 889, RowH = 214, RowPad = 18;
            public const float LevelX = 3, LevelStep = 150, LevelY = 8.4f, LevelW = 141, LevelH = 196, LevelCellTop = 89;
            public const float OnlineX = 3.4f, OnlineStep = 134, OnlineY = 9.3f, OnlineW = 124, OnlineH = 172, OnlineCellTop = 78;
            public const float BarSize = 14;
            public const float BarX = 586, BarY = 477, BarW = 300, BarH = 20, BarRise = 10;
        }

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class Thanks
        {
            public const float ScrollH = 545;
            public const float RechargeHeaderY = 28, SpendHeaderY = 300.6f;
            public const float RowX = 19.8f, RechargeRowY = 64.4f, SpendRowY = 338, RowW = 889, RowH = 193.4f, RowPad = 16;
            public const float CardX = 1.8f, CardStep = 134, CardY = 9.6f, CardW = 126.7f, CardH = 174.4f, CellTop = 75;
        }

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class GroupBuy
        {
            public const float ScrollTop = 160.6f, PackStep = 249;
            public const float UntilSize = 16, HintSize = 14;
            public static readonly Rect Until = new Rect(25.3f, 22.4f, 500, 24);
            public static readonly Rect Hint = new Rect(403, 22.4f, 500, 24);
            public const string BarTrack = "ui/gift_bar_track", BarFill = "ui/gift_bar_fill";
            public static readonly Vector4 TrackSlice = new Vector4(14, 14, 12, 12);
            public static readonly Vector4 FillSlice = new Vector4(10, 10, 9, 9);
            public static readonly Rect Track = new Rect(82, 72.8f, 583, 24);
            public const float FillX = 2, FillY = 2.5f, FillMinW = 20, FillW = 579, FillH = 19;
            public const float BarTextSize = 14;
            public static readonly Rect BarText = new Rect(0, -2.5f, 583, 24);
            public const string Medal = "ui/gift_medal";
            public static readonly Rect MedalRect = new Rect(23.7f, 54.4f, 60, 60);
            public const float PackTop = 124;
            public const float RowX = 19.8f, RowDy = 36.6f, RowW = 889, RowH = 196.4f, RowPad = 190, CardStep = 136;
            public const string PackGold = "ui/gift_pack_gold", PackPlum = "ui/gift_pack_plum";
            public static readonly Rect Pack = new Rect(6.2f, 20.4f, 164, 157);
            public const float PackNameSize = 16;
            public static readonly Rect PackName = new Rect(0, 1, 164, 22);
            public const int MaxPackRewards = 2;
            public const float PackCellX = 32, PackCellY = 48.4f;
            public static readonly Rect PackButton = new Rect(31.7f, 115, 101.7f, 32);
            public const float CardX = 189.2f, CardY = 9.4f, CardW = 129, CardH = 176.7f, CellTop = 79;
        }

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class Giftcode
        {
            public static readonly Rect Left = new Rect(19.8f, 70, 378, 393);
            public static readonly Rect Right = new Rect(411.5f, 70, 497, 393);
            public const string Ticket = "ui/gift_ic_ma_qua";
            public static readonly Rect TicketRect = new Rect(176.4f, 130, 64, 64);
            public const float PromptSize = 18;
            public static readonly Rect Prompt = new Rect(19.8f, 197, 378, 24);
            public const string Input = "ui/gift_input";
            public static readonly Rect InputBg = new Rect(43, 227, 330.6f, 54);
            public const float InputSize = 16, InputPadX = 10, InputPadY = 4;
            public const int InputMax = 32;
            public static readonly Rect InputRect = new Rect(0, 0, 330.6f, 54);
            public const float NoteSize = 14;
            public static readonly Rect Warn1 = new Rect(19.8f, 293, 378, 18);
            public static readonly Rect Warn2 = new Rect(19.8f, 311, 378, 18);
            public static readonly Rect Mail = new Rect(19.8f, 331, 378, 18);
            /// <summary>Lời kết quả thay dòng <see cref="Mail"/>: cùng y, lùi 12 mỗi bên (<c>sqn.draw</c>: x 12, rộng máng − 24, căn giữa,
            /// xuống dòng); cao đủ hai dòng.</summary>
            public const float MessageInset = 12;
            public static readonly Rect Message = new Rect(19.8f + MessageInset, 331, 378 - 2 * MessageInset, 36);
            public static readonly Rect Confirm = new Rect(137.6f, 358.8f, 140.5f, 34);
            public static readonly Rect ListHeader = new Rect(546, 82.7f, 228, 29);
            public const float ListHeaderSize = 16;
            public const float EmptySize = 16;
            public static readonly Rect Empty = new Rect(411.5f, 250, 497, 24);
            public const int MaxCodes = 4;
            public const float CodeY = 128.8f, CodeStep = 80;
            public const string Row = "ui/gift_row", RowDim = "ui/gift_row_dim";
            public const float RowX = 423.7f, RowW = 472, RowH = 72;
            public const float CodeSize = 18;
            public static readonly Rect Code = new Rect(17.8f, 9, 300, 26);
            public static readonly Rect Note = new Rect(17.8f, 38, 360, 22);
            public static readonly Rect Used = new Rect(0, 25, 454.3f, 22);
        }

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class FirstCharge
        {
            public static readonly Rect FrameRect = new Rect(36, 44, 996, 450);
            public const string Plate = "ui/gift_title_red";
            public static readonly Rect PlateRect = new Rect(357.8f, 5.1f, 352.4f, 77.8f);
            public const float TitleSize = 18;
            public static readonly Rect Title = new Rect(0, 9.2f, 352.4f, 40);
            public static readonly Rect CloseRect = new Rect(1012, 28, 33.4f, 33.2f);
            public const int MaxCards = 3;
            public const float CardX = 121, CardStep = 290, CardY = 109.4f, CardW = 245.6f, CardH = 359;
            public const string Column = "ui/gift_column_red";
            public static readonly Vector4 ColumnSlice = new Vector4(40, 40, 60, 60);
            public const string PriceTab = "ui/gift_price_tab";
            public static readonly Rect Price = new Rect(29, -23.4f, 188, 43);
            public const float PriceSize = 18;
            public const float CellsMid = 154;
            public static readonly Rect Button = new Rect(52.6f, 298.6f, 140.5f, 34);
        }
    }
}
