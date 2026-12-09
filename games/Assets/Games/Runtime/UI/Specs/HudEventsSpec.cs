using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs: số đo chép từ HudPanels.cs cũ, nay dùng ở EventsWindow.cs
    public static class HudEventsSpec
    {
        public static readonly Rect Box = new Rect(288, 78, 491, 335);
        public static readonly Vector4 Grow = new Vector4(2, -1, 2, 3);
        public static readonly Rect Cards = new Rect(19, 45, 199, 199);
        public static readonly Rect Info = new Rect(224.5f, 45, 246.5f, 199);
        public static readonly Rect Text = new Rect(240, 110, 215, 60);
        public const float TextSize = 16;
        public const int Rows = 3, Columns = 3;
        public const float CardX = 36.7f, CardStepX = 56.7f, CardY = 64, CardStepY = 56.2f, CardSize = 48;
        public const string Mark = "unclassified/quest";
        public static readonly Rect MarkRect = new Rect(9, 3.5f, 30, 41);
        public static readonly Rect Flips = new Rect(0, 250, 491, 22);
        public static readonly Rect Choose = new Rect(111, 276.4f, 127, 37.6f);
        public static readonly Rect Flip10 = new Rect(251, 276.4f, 127, 37.6f);

        // Phần dưới đây theo binary 1.1.2 (captures/evidence-luckyflip-0212/README.md, đọc tĩnh 02/12).

        /// <summary>Ô đã có món: <c>ui/slot_empty.png</c> 48 rồi icon món (<c>com.g.t.sqfs</c> 0x39516c0, <c>com.d.sqk.aM</c>).</summary>
        public const string Cell = HudListSpec.SlotEmpty;

        /// <summary>Dấu chọn ô <c>com.g.t.sqbv</c>: 4 góc của <c>slot-focus</c> (12 trên ảnh 28), nảy 3 mỗi 5 nhịp (như ô túi).</summary>
        public const string Focus = "slot-focus";
        public const float FocusImage = 28, FocusSrc = 12, FocusSize = 12, FocusBounce = 3;
        public const int FocusTicks = 5;

        /// <summary>Đáy hàng trên (lưới và khung chi tiết): các phần sau xếp dưới đây.</summary>
        public const float BodyBottom = 244;

        /// <summary>Hai hàng quà <c>com.g.t.sqej</c>: bảng padTop 8 (<c>sqcp.f</c>), mỗi hàng có món height 48 padTop 4, 5 món mỗi
        /// hàng; ô 48 cách 50 (<c>sqej.draw</c> 0x388f98c <c>add 0x32</c>), rộng n × 50 − 2 (<c>getPrefWidth</c> 0x388cf9c), giữa
        /// hàng (ô bảng mặc định canh giữa).</summary>
        public const float RewardPad = 8, RewardRowPad = 4, RewardRowH = 48, RewardCell = 48, RewardStep = 50;
        public const int RewardPerRow = 5, RewardRows = 2;

        /// <summary>Chữ kết quả <c>sqcp.o</c>: lb-regular-16, màu <c>sqb.t</c>, xuống dòng, canh giữa, rộng 455, padTop 6.</summary>
        public const float ResultPad = 6, ResultW = 455, ResultSize = 16;
        public const uint ResultInk = 0x165526;

        /// <summary>Khung chi tiết khi chọn ô có món: tên đậm, mô tả dưới (cách vẽ <c>sqcn</c> CÒN MỞ).</summary>
        public static readonly Rect InfoName = new Rect(234, 60, 227, 40);
        public static readonly Rect InfoDesc = new Rect(234, 104, 227, 130);

        // Thưởng mốc lượt lật (project đặt, giao thức 16; game-server/docs/rules/lucky.md#thưởng-mốc): có đợt thì phần dưới khung chi
        // tiết là cụm mốc, xếp từ đáy lên: dòng "Đã lật 23/50 lượt · Kết thúc …", hàng pill số mốc, thanh dài, hàng rương ngồi trên
        // thanh. Phần trên (tới EventTop(n)) là quà của mốc, hay tên và mô tả thẻ.

        /// <summary>
        /// Thanh tiến độ mảnh 10 gần hết bề rộng khung (mép phải chừa nửa rương đang chọn cộng viền), hai đầu tròn giữ tỉ lệ của
        /// ảnh: máng là rãnh bạc sáng viền tối (<c>chau_flag_bar_fill</c>, 208 × 16), phần đầy vàng cam viền nâu của thanh Điểm danh
        /// (<c>checkin_bar_fill</c>, 400 × 36). Phần đầy theo <see cref="Games.Core.Lucky.LuckyBoard.MilestoneEvent.Progress"/>; mỗi mốc
        /// một vạch vàng (<c>slider_mark</c>) trên thanh.
        /// </summary>
        public static readonly Rect EventBar = new Rect(236, 185, 208, 10);
        public const string BarTrack = "unclassified/chau_flag_bar_fill", BarFill = "unclassified/checkin_bar_fill";
        public const string Tick = "ui/x1/slider_mark";
        public const float TickW = 3, TickH = 10;

        /// <summary>
        /// Dòng cuối: "Đã lật 23/50 lượt · Kết thúc: 09:00 09/12" (số lượt màu nhấn); không vừa một dòng thì xuống hai dòng, chữ nhỏ
        /// dần tới <see cref="StatusMinSize"/>.
        /// </summary>
        public static readonly Rect Status = new Rect(231, 214, 234, 28);
        public const float StatusSize = 12, StatusMinSize = 9;
        public const uint StatusInk = 0x1A1A1A;
        public const string AccentHex = "C85A00";
        public const float EventTextSize = 14;

        /// <summary>
        /// Rương mốc (rương nhỏ của Điểm danh, ảnh 62 × 60) ngồi trên thanh, tâm ở điểm mốc, đáy lấn xuống thanh <see cref="ChestSit"/>;
        /// rộng tối đa <see cref="ChestMaxW"/> (ít mốc), hẹp lại khi nhiều mốc. Đã đạt: rương mở, sáng (không thêm dấu tích).
        /// Chưa đạt: rương đóng, xám. Đang chọn: lớn thêm <see cref="ChestPick"/> (không quá chỗ của rương) và
        /// có viền vàng sáng ôm theo hình rương (<see cref="PickRim"/>, <see cref="PickRimInk"/>; không dùng ảnh vầng sáng vuông của ô
        /// món); trên rương chừa <see cref="PickPad"/>.
        /// </summary>
        public const string Chest = HudCheckinSpec.Portrait.ChestSmall, ChestOpen = "unclassified/checkin_chest_open";
        public const float ChestMaxW = 32, ChestAspect = 60f / 62, ChestGap = 2, ChestSit = 3, ChestPick = 1.1f, PickPad = 3;
        /// <summary>Viền của rương đang chọn: bóng chữ <c>Outline</c> của uGUI lệch <see cref="PickRim"/> đơn vị theo bốn góc, màu vàng
        /// sáng (ARGB), nhân với độ trong của rương.</summary>
        public const float PickRim = 1;
        public const uint PickRimInk = 0xF2FFD54A;
        /// <summary>Vùng chạm của một rương: rộng tối đa chừng này (hẹp hơn khi mốc dày), từ đỉnh rương tới đáy pill.</summary>
        public const float ChestHitW = 34;
        /// <summary>Rương (cả viền khi đang chọn), pill, dòng cuối cách mép trái, phải của khung chi tiết ít nhất chừng này (viền khung).</summary>
        public const float ChestEdge = 6;
        public static readonly Color ChestDim = new Color(0.62f, 0.62f, 0.62f, 0.75f);
        /// <summary>Rương chưa đạt đang chọn: xám như <see cref="ChestDim"/> nhưng đặc, để viền vàng sau rương không lộ qua thân rương.</summary>
        public static readonly Color ChestDimPicked = new Color(ChestDim.r, ChestDim.g, ChestDim.b, 1);

        /// <summary>
        /// Số lượt của mốc trong pill nhỏ dưới thanh (xanh nhạt viền xanh <c>list_selection</c>; chữ tối khi đã đạt, xám khi chưa,
        /// cam khi rương đang chọn), giữa ở điểm mốc, kẹp trong khung. Mốc dày quá thì chỉ hiện pill không chồng nhau, ưu tiên rương
        /// đang chọn, mốc kế, mốc cuối, rồi từ trái sang (rương nào cũng chạm được, đầu khung quà ghi số lượt).
        /// </summary>
        public const string Pill = "ui/x1/list_selection";
        public static readonly Vector4 PillSlice = new Vector4(6, 6, 6, 6);
        public const float PillY = 199, PillH = 13, PillSize = 10, PillPad = 4, PillMinW = 18, PillGap = 2;
        public const uint PillInk = 0x3A2A1A, PillInkDim = 0x8A8A8A, PillInkPicked = 0xC85A00;

        /// <summary>Đỉnh cụm mốc khi có <paramref name="n"/> mốc: trên rương đang chọn (lớn nhất) và viền của nó một chút. Ít mốc thì
        /// rương to, cụm cao; nhiều mốc thì rương nhỏ, phần trên rộng ra.</summary>
        public static float EventTop(int n) => ChestRect(0, Mathf.Max(1, n), true).y - PickPad - 1;

        /// <summary>Có đợt: mô tả thẻ chỉ dùng phần trên cụm mốc.</summary>
        public static Rect InfoDescShort(int n) => new Rect(InfoDesc.x, InfoDesc.y, InfoDesc.width, Mathf.Max(0, EventTop(n) - 2 - InfoDesc.y));

        /// <summary>
        /// Quà của mốc ở phần trên (rương đang chọn, không thì mốc kế chưa đạt): đầu khung (số mốc màu nhấn), ô món (5 ô mỗi hàng, tối
        /// đa 2 hàng; một hàng ô 42, hai hàng ô nhỏ lại 26), rồi tên các món "tên x số lượng" chữ nhỏ màu tối ngay dưới ô
        /// (<see cref="GiftNamesGap"/>), xuống dòng. Chữ không vừa thì nhỏ dần tới <see cref="GiftNamesMinSize"/>, rồi bớt món ở cuối và
        /// thêm "…" (chạm ô món vẫn xem được tên và mô tả). Cả khối (đầu khung, ô, tên) nằm giữa theo chiều dọc phần trên cụm mốc.
        /// </summary>
        public static readonly Rect GiftTitle = new Rect(234, 47, 227, 17);
        public const float GiftCell = 42, GiftStep = 48, GiftRowStep = 44;
        public const float GiftCellSmall = 26, GiftStepSmall = 32, GiftRowStepSmall = 28;
        public const float GiftY = 66;
        public const int GiftPerRow = 5;
        public const float GiftLeft = 224.5f, GiftWidth = 246.5f;
        public const float GiftNamesX = 236, GiftNamesW = 223, GiftNamesGap = 3, GiftNamesSize = 11, GiftNamesMinSize = 9;
        /// <summary>Đo tên quà (và dòng cuối) với ô hẹp hơn (phần này của bề rộng) và thấp hơn <see cref="FitSlackH"/> rồi vẽ ở ô đủ:
        /// canvas thật dựng chữ ở cỡ điểm ảnh khác nên chữ rộng, cao hơn chút, thiếu chỗ thì dòng cuối bị cắt. Tên quà nhiều dòng hơn
        /// nên cần dư <see cref="FitRoomH"/>: vừa khi chữ đo được cộng chừng đó không quá chỗ có, ô vẽ cao đúng chừng đó.</summary>
        public const float FitWidth = 0.9f, FitSlackH = 2, FitRoomH = 4;
        public const uint GiftNamesInk = 0x3A2A1A;

        /// <summary>Ô món của quà mốc khi có <paramref name="count"/> món: cỡ ô, bước ngang, bước hàng, số hàng.</summary>
        public static (float cell, float step, float rowStep, int rows) GiftGrid(int count)
        {
            int rows = count > GiftPerRow ? 2 : count > 0 ? 1 : 0;
            return rows == 2 ? (GiftCellSmall, GiftStepSmall, GiftRowStepSmall, 2) : (GiftCell, GiftStep, GiftRowStep, rows);
        }

        /// <summary>Chỗ tối đa cho tên các món dưới hàng ô khi quà có <paramref name="count"/> món và đợt có <paramref name="n"/> mốc
        /// (đáy trên cụm mốc).</summary>
        public static Rect GiftNames(int count, int n)
        {
            (float cell, _, float rowStep, int rows) = GiftGrid(count);
            float top = GiftY + (rows > 0 ? (rows - 1) * rowStep + cell : 0) + GiftNamesGap;
            return new Rect(GiftNamesX, top, GiftNamesW, Mathf.Max(0, EventTop(n) - top));
        }

        /// <summary>Dòng "Đạt mốc N lượt: quà đã gửi vào Hòm thư" sau một lần lật (chữ LuckyResult sau <c>\n</c>): chữ xanh, ngay trên
        /// cụm mốc, cao theo số dòng, tối đa tới đáy tên thẻ (<see cref="InfoName"/>); mô tả thẻ co lại phía trên.</summary>
        public const float ReachedSize = 12, ReachedW = 227, ReachedX = 234;
        public const uint ReachedInk = 0x1C8C2C;

        /// <summary>Tâm ngang và bề rộng chỗ của rương <paramref name="i"/> trong <paramref name="n"/> rương: tâm ở điểm (i + 1) / n của
        /// thanh, nên khớp đúng chỗ thanh đầy tới khi đạt mốc đó (<see cref="Games.Core.Lucky.LuckyBoard.MilestoneEvent.Progress"/>).</summary>
        public static (float center, float slot) ChestAt(int i, int n)
        {
            float slot = EventBar.width / Mathf.Max(1, n);
            return (EventBar.x + slot * (i + 1), slot);
        }

        /// <summary>Khung ảnh rương <paramref name="i"/> trong <paramref name="n"/> rương (đang chọn thì lớn hơn), đáy lấn xuống thanh.</summary>
        public static Rect ChestRect(int i, int n, bool picked)
        {
            (float cx, float slot) = ChestAt(i, n);
            float w = Mathf.Min(ChestMaxW, slot - ChestGap);
            if (picked) w = Mathf.Min(w * ChestPick, slot);
            float h = w * ChestAspect;
            return new Rect(cx - w / 2, EventBar.y + ChestSit - h, w, h);
        }

        /// <summary>Chỗ rương đang chọn chiếm kể cả viền: lùi ra <see cref="PickRim"/> quanh <paramref name="chest"/>.</summary>
        public static Rect PickRect(Rect chest) => new Rect(chest.x - PickRim, chest.y - PickRim, chest.width + 2 * PickRim, chest.height + 2 * PickRim);

        /// <summary>Pill rộng <paramref name="w"/> giữa ở <paramref name="cx"/>, kẹp trong khung chi tiết (cách viền <see cref="ChestEdge"/>).</summary>
        public static Rect PillRect(float cx, float w)
        {
            float lo = Info.x + ChestEdge, hi = Info.xMax - ChestEdge;
            return new Rect(Mathf.Clamp(cx - w / 2, lo, hi - w), PillY, w, PillH);
        }
    }
}
