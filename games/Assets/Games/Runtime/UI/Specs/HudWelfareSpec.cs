using Games.Core.Common;
using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>Ảnh của một vai khung quà: khoá HudArt, viền 9 mảnh (trái, phải, trên, dưới, đơn vị stage) và màu nhân (RGB).
    /// Đổi ảnh một vai = đổi một dòng ở <see cref="HudWelfareSpec.Frames"/>.</summary>
    public readonly struct GiftArt
    {
        public readonly string Key;
        public readonly Vector4 Slice;
        public readonly uint Tint;

        public GiftArt(string key, Vector4 slice, uint tint = Palette.Gift.NoTint)
        {
            Key = key;
            Slice = slice;
            Tint = tint;
        }
    }

    // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
    public static class HudWelfareSpec
    {
        // docs/app/hud-windows.md#phúc-lợi-bản-làm-lại: project đặt 05/12: khung ui/x1 thay gift_* (người dùng chọn), rồi vẽ lại bằng Codex từ
        // chính ảnh ui/x1 (design/ui-art/gift/, PNG 2× cỡ vẽ, viền 9 mảnh dưới đây = nửa số px của PNG). Mỗi vai khung một dòng
        // (Phúc lợi, Nạp đầu, Nạp Kim); ảnh minh hoạ (rương, đống Kim, icon, dấu tích) giữ nguyên ở spec từng cửa sổ.
        // Chỉ vai vòng (Ring) và nhãn Nạp Kim được để null (bỏ ảnh); các vai còn lại là khung chứa nội dung, null sẽ lỗi.
        public static class Frames
        {
            static readonly Vector4 Card = new Vector4(22, 22, 22, 22), Label = new Vector4(20, 20, 0, 0), Column = new Vector4(28, 28, 28, 28),
                Price = new Vector4(26, 26, 0, 0), Pack = new Vector4(20, 20, 46, 20), Ribbon = new Vector4(11, 20, 0, 0), Bonus = new Vector4(14, 14, 0, 0),
                Row = new Vector4(18, 18, 18, 18), Input = new Vector4(15, 15, 15, 15), Cell = new Vector4(12, 12, 12, 12), Bar = new Vector4(13, 13, 0, 0),
                Fill = new Vector4(10, 10, 0, 0);

            /// <summary>Thẻ mốc (Online, thăng cấp, "Ngày N" Điểm danh): chưa đạt (xanh), nhận được (vàng), đã nhận (xám). PNG 282 × 392.</summary>
            public static readonly GiftArt CardBody = new GiftArt("ui/gift_card", Card),
                CardClaimable = new GiftArt("ui/gift_card_on", Card),
                CardDone = new GiftArt("ui/gift_card_done", Card);
            /// <summary>Vòng sau thân thẻ nhận được (lùi ra <see cref="RingPad"/> mỗi bên); khoá null = không vẽ (thẻ vàng đã đủ nổi).</summary>
            public static readonly GiftArt CardClaimableRing = new GiftArt(null, Card);
            /// <summary>Tấm nhãn trên thẻ ("Lv.30", "60'", "Ngày N") theo trạng thái thẻ. PNG 240 × 52.</summary>
            public static readonly GiftArt CardLabel = new GiftArt("ui/gift_card_label", Label),
                CardLabelClaimable = new GiftArt("ui/gift_card_label_on", Label),
                CardLabelDone = new GiftArt("ui/gift_card_label_done", Label);
            /// <summary>Cột Nạp đầu (PNG 492 × 718) và tấm giá "20K" đè mép trên cột (PNG 376 × 86).</summary>
            public static readonly GiftArt FirstChargeColumn = new GiftArt("ui/gift_column_red", Column),
                FirstChargePrice = new GiftArt("ui/gift_price_tab", Price);
            /// <summary>Thẻ gói Nạp Kim (PNG 292 × 660, dải đầu xanh/vàng/xám cho chữ "Gói N"): thường, HOT, đã mua; dải "HOT"
            /// (PNG 132 × 44, khía bên phải), tấm "+N" (PNG 208 × 52). Vòng HOT, tấm "Gói N": khoá null = không vẽ (thẻ có sẵn dải đầu).</summary>
            public static readonly GiftArt TopUpPack = new GiftArt("unclassified/iap_card", Pack),
                TopUpPackHot = new GiftArt("unclassified/iap_card_hot", Pack),
                TopUpPackBought = new GiftArt("unclassified/iap_card_off", Pack),
                TopUpHotRing = new GiftArt(null, Pack),
                TopUpLabel = new GiftArt(null, Label),
                TopUpRibbon = new GiftArt("unclassified/iap_ribbon", Ribbon),
                TopUpBonus = new GiftArt("unclassified/iap_bonus", Bonus);
            /// <summary>Nhãn đầu mục (PNG 322 × 60): vàng ("Quà hôm nay", "Quà thăng cấp:", "Danh sách mã quà", tháng, "Kim hiện có:"),
            /// xanh ("Quà online:").</summary>
            public static readonly GiftArt HeaderGold = new GiftArt("ui/gift_label_gold", Label), HeaderBlue = new GiftArt("ui/gift_label_blue", Label);
            /// <summary>Dòng mã quà (PNG 944 × 144, đã nhập thì xám) và ô nhập mã (PNG 660 × 108).</summary>
            public static readonly GiftArt CodeRow = new GiftArt("ui/gift_row", Row),
                CodeRowUsed = new GiftArt("ui/gift_row_dim", Row),
                CodeInput = new GiftArt("ui/gift_input", Input);
            /// <summary>Ô lịch Điểm danh (dọc, PNG 100 × 100): thường, ngày đã qua chưa điểm danh, hôm nay (viền vàng sẵn; vòng null).</summary>
            public static readonly GiftArt CalendarCell = new GiftArt("ui/gift_cal_cell", Cell),
                CalendarMissed = new GiftArt("ui/gift_cal_missed", Cell),
                CalendarToday = new GiftArt("ui/gift_cal_today", Cell),
                CalendarTodayRing = new GiftArt(null, Cell);
            /// <summary>Thanh tiến độ (mốc tháng, phút online khi dọc): máng xám nhạt (PNG 600 × 52, chữ trên nó nâu), phần đầy vàng
            /// (PNG 600 × 40); cùng bộ với thanh trượt Cài đặt (design/ui-art/settings/draw.py).</summary>
            public static readonly GiftArt BarTrack = new GiftArt("ui/gift_bar_track", Bar), BarFill = new GiftArt("ui/gift_bar_fill", Fill);

            /// <summary>Vòng vàng (thẻ nhận được, gói HOT, ô hôm nay) lùi ra ngoài thân mỗi bên.</summary>
            public const float RingPad = 3, CalendarRingPad = 2;
            /// <summary>Tấm nhãn thẻ: lùi vào mỗi bên, cao; giữa dọc ở chỗ chữ nhãn cũ (cao thẻ × LabelRatio).</summary>
            public const float LabelInset = 10, LabelH = 26;
            /// <summary>Dấu đã nhận (ảnh minh hoạ giữ nguyên) ở góc dưới phải thẻ.</summary>
            public const string DoneCheck = "unclassified/cal_check";
            public const float DoneCheckSize = 28, DoneCheckInset = 6;
            /// <summary>Chữ trên tấm xanh/vàng: trắng viền đen như tab ui/x1.</summary>
            public static Color PlateInk => UiColor.Of(Palette.Gift.PlateInk);
            public const float PlateOutline = HudFontSpec.Outline;
        }

        // docs/app/hud-windows.md#bảng-màu-nhóm-b
        public static class Colors
        {
            public static readonly Color DimIcon = new Color(0.55f, 0.55f, 0.55f, 1);
        }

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
            /// <summary>Ô quà = ô đồ gốc <c>ui/x1/slot_empty</c> rồi icon món, như game vẽ ô đồ (<c>com.g.t.sqfs</c> 0x39516c0, HudEventsSpec.Cell);
            /// trước là <c>row_card</c> trắng, mất hẳn trên thân thẻ trắng (người dùng 05/12: "vật phẩm không có khung").</summary>
            public const string Frame = HudListSpec.SlotEmpty;
            public const float Size = 47;
            public const float IconInset = 0.08f, IconScale = 0.84f;
            public const float QuantityInsetX = 2;
        }

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class Card
        {
            /// <summary>Tâm dọc tấm nhãn = cao thẻ × LabelRatio (chỗ chữ nhãn của thẻ gift cũ); ảnh và tấm ở <see cref="Frames"/>.</summary>
            public const float LabelRatio = 0.122f, LabelSize = 16;
            public const int CellsPerRow = 2;
            public const float CellStep = 52, CellGap = 5;
        }

        public static readonly Rect Scroll = new Rect(0, 46, 922, 428);

        /// <summary>Chấm đỏ của tab nhấp nháy khi còn quà chưa nhận, project đặt 16/12 (người dùng chọn): một nhịp sáng → mờ → sáng.</summary>
        public static class DotBlink
        {
            public const float Period = 0.9f, MinAlpha = 0.15f;
        }

        // docs/remake/portrait-mode.md#phúc-lợi: khung com.g.g.sqf (lớp con sqc) khi dọc, giả lập 04/12 trên 1.1.2. sqf.d(FF) 0x2f0e1a0 đặt
        // k = 6, m = W − 12, l = 42, n = H − 48 (khung), t = min(340, W − 132) (tấm tên), y = (W − 36)/3 (bước cột), x = 86 (hàng tab đầu),
        // ScrollPane (22, 86 + 74·hàng + 6) rộng W − 44, cách đáy 26. sqf.c(Batch) 0x2f2062c vẽ: tab sqh.dN 112 × 68 ở (18 + c·y + (y − 112)/2,
        // 86 + 74·hàng), tab đang chọn sqh.dO (x − 6, y − 4) 124 × 76, icon 36 ở (x + 42, y + 5) (chọn: y + 2), chữ giữa (x + 56, y + 51);
        // tấm tên sqd.a9 0x2edc2f4: ảnh (k + (m − t)/2, 4) t × 80, chữ giữa (W/2, 38); nút đóng (k + m − 40, 24) 44 × 44.
        // sqf.b(Batch) 0x2f1fcc4: khung (k, l, m, n). 500 × 1068, 7 tab (1.2.0): ScrollPane (22, 314) 456 × 728 khớp Frida P-welfare.tw.log.
        // Bản làm lại giữ ô khung (k, l, m, n) nhưng vẽ khung xanh ui/x1 (HudChrome.DialogFrame), không vẽ tấm tên / nút đóng của sqf
        // (project đặt 05/12: khung xanh ui/x1 thay bộ gift_*, người dùng chọn); hàng tab tính theo số tab đang hiện.
        public static class Portrait
        {
            public const float FrameX = 6, FrameTop = 42, FrameTrim = 12, FrameBottomTrim = 48;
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

            /// <summary>Ô tab thứ <paramref name="i"/> (chưa chọn); tab đang chọn lấy <see cref="On"/>.</summary>
            public static Rect Tab(int i, float stageW)
            {
                float p = Pitch(stageW);
                return new Rect(ColX + (i % Columns) * p + (p - TabW) / 2, TabTop + (i / Columns) * TabStep, TabW, TabH);
            }

            public static Rect On(Rect tab) => new Rect(tab.x + OnDx, tab.y + OnDy, OnW, OnH);

            /// <param name="tabs">số tab đang hiện (tab ẩn không giữ hàng).</param>
            public static Rect View(int tabs, float stageW, float stageH)
            {
                float top = TabTop + Rows(tabs) * TabStep + ScrollGap;
                return new Rect(ScrollX, top, stageW - ScrollTrim, stageH - top - ScrollBottom);
            }
        }

        public const float RowInset = 6;
        public const float FocusViewW = 877, FocusPad = 3;

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class Header
        {
            public const float PlateX = 26.4f, PlateW = 161, PlateH = 30;
            public const float TextSize = 16;
            public const float ProgressX = 203, ProgressW = 400;
            public const float ButtonX = 762.6f, ButtonRise = 2.5f, ButtonW = 140.5f, ButtonH = 35;
        }

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class Checkin
        {
            public const int Rewards = 10, Columns = 5;
            public const float CellX = 414.5f, CellStepX = 55.6f, CellY = 152, CellStepY = 92, CellSize = 46;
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
        public static class Giftcode
        {
            public static readonly Rect Left = new Rect(19.8f, 70, 378, 393);
            public static readonly Rect Right = new Rect(411.5f, 70, 497, 393);
            /// <summary>Phong thư gốc của Hòm thư (phần thưởng gửi vào hộp thư) thay vé <c>gift_ic_ma_qua</c> vẽ AI (người dùng chọn 05/12).</summary>
            public const string Ticket = HudMailSpec.Row.IconClosed;
            public static readonly Rect TicketRect = new Rect(176.4f, 130, 64, 64);
            public const float PromptSize = 18;
            public static readonly Rect Prompt = new Rect(19.8f, 197, 378, 24);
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
            public const float RowX = 423.7f, RowW = 472, RowH = 72;
            public const float CodeSize = 18;
            public static readonly Rect Code = new Rect(17.8f, 9, 300, 26);
            public static readonly Rect Note = new Rect(17.8f, 38, 360, 22);
            public static readonly Rect Used = new Rect(0, 25, 454.3f, 22);
        }

        // docs/app/hud-windows.md#tab-mốc-tiêu: tab riêng của bản làm lại (Mốc tiêu, Mốc nạp dùng chung số đo), ghép từ nhãn, thẻ, thanh của tab Online.
        public static class Spend
        {
            public const float HeaderY = 14, TimeY = 50, TimeH = 20, RowY = 76, RowTrim = 18, Gap = 12, BarH = 26, NoteGap = 8, NoteH = 40, Pad = 6;
            public const float TextSize = 14;

            /// <summary>Chân thẻ: nút Nhận, hay chữ Đã nhận, Chưa đủ.</summary>
            public const float FootH = 34, FootRise = 8, FootButtonW = 96, FootButtonH = 30;

            /// <summary>Nửa cao nhãn thẻ và viền dưới thẻ: các ô quà nằm giữa khoảng còn lại; từ hàng ô thứ ba thẻ cao thêm.</summary>
            const float LabelHalf = 14, CardPad = 12;

            public static float CardH(int cellRows) =>
                cellRows <= 2 ? Online.LevelH : (LabelHalf + Card.CellStep * cellRows + 2 * CardPad) / (1 - Card.LabelRatio);

            public static float CellTop(float cardH, int cellRows) =>
                (cardH * Card.LabelRatio + LabelHalf + cardH - CardPad - (Card.CellStep * cellRows - Card.CellGap)) / 2;

            public static int CellRows(int items) => (items + Card.CellsPerRow - 1) / Card.CellsPerRow;
        }

        // docs/app/hud-windows.md#phúc-lợi-các-tab-ngoài-điểm-danh
        public static class FirstCharge
        {
            public static readonly Rect FrameRect = new Rect(36, 44, 996, 450);
            public const int MaxCards = 3;
            public const float CardX = 121, CardStep = 290, CardY = 109.4f, CardW = 245.6f, CardH = 359;
            public static readonly Rect Price = new Rect(29, -23.4f, 188, 43);
            public const float PriceSize = 18;
            public const float CellsMid = 154;
            public static readonly Rect Button = new Rect(52.6f, 298.6f, 140.5f, 34);
        }
    }
}
