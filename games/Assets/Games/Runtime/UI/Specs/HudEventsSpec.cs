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
    }
}
