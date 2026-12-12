using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudchatcs
    public static class HudChatSpec
    {
        public const string Panel = "ui/chat_mini_bg";
        public static readonly Vector4 PanelSlice = new Vector4(4, 4, 4, 4);
        public static readonly Rect PanelRect = new Rect(302, 317, 464, 174);
        public static readonly Rect Messages = new Rect(10, 4, 404, 112);
        public const float LineSpacing = 2;

        public const string Expand = "ui/chat_expand";
        public static readonly Rect ExpandRect = new Rect(420, 6, 36, 36);

        public const string Channel = "ui/chat_channel_btn";
        public static readonly Vector4 ChannelSlice = new Vector4(12, 12, 0, 0);
        public static readonly Rect ChannelRect = new Rect(10, 130, 76, 24);
        public const float ChannelSize = 14;

        public const string Input = "ui/chat_input_bg";
        public static readonly Vector4 InputSlice = new Vector4(6, 6, 0, 0);
        public const float InputFontSize = 15;
        public const float InputPadX = 8, InputPadY = 4;
        public const int MaxChars = 100;
        public static readonly Rect InputRect = new Rect(92, 120, 312, 44);

        public const string Send = "ui/chat_send";
        public static readonly Rect SendRect = new Rect(410, 120, 44, 44);

        public const string Button = "unclassified/iconchat";
        public static readonly Rect ButtonRect = new Rect(305, 438, 44, 44);
        // docs/remake/portrait-mode.md#hud-bản-đồ: com.g.t.sqci khi dọc 16,736 40×40 (Frida P-map.tw.log 03/12, khung dọc 500×1068).
        public static readonly Rect PortraitButtonRect = new Rect(16, 736, 40, 40);
        public const float ButtonPanelWidth = 464, ButtonGap = 8, ButtonMinX = 305;

        // docs/remake/portrait-mode.md#thanh-chat-khi-dọc: sqba.a(FFZ) 0x3700470 khi dọc (giả lập 03/12) setBounds(b(w, true) = 8,
        // a(h, true) = 268 + R (0x36ff54c, R = sqag.a(h): 1068 → 280, 889 → 268), c(w, true) = w − 16 (0x36ffad8), …); cao 150 lúc mở
        // (Frida P-chat.tw.log v.sqba 8, 638, 484 × 150). Bên trong theo sqba.layout 0x3700fd8 (giả lập ở 464 × 174 và 484 × 150, khớp
        // tw.log: ô nhập 100, 734, 332 × 44; danh sách 18, 642, 424 × 88; kênh 18, 744; gửi 438, 734; mở rộng 448, 644).
        public static class Portrait
        {
            public const float X = 8, Bottom = 268, SidePad = 16, Height = 150;
            public const float ListRight = 60, ListBottom = 62, ExpandRight = 44, RowBottom = 54, ChannelBottom = 44, InputRight = 152, SendRight = 54;

            public static Rect Panel(int stageW, int stageH) =>
                new Rect(X, HudStageSpec.PortraitHeight - (Bottom + HudControlsSpec.Portrait.Lift(stageH)) - Height, stageW - SidePad, Height);

            public static Rect Messages(float w, float h) => new Rect(HudChatSpec.Messages.x, HudChatSpec.Messages.y, w - ListRight, h - ListBottom);
            public static Rect Expand(float w) => new Rect(w - ExpandRight, ExpandRect.y, ExpandRect.width, ExpandRect.height);
            public static Rect Channel(float h) => new Rect(ChannelRect.x, h - ChannelBottom, ChannelRect.width, ChannelRect.height);
            public static Rect Input(float w, float h) => new Rect(InputRect.x, h - RowBottom, w - InputRight, InputRect.height);
            public static Rect Send(float w, float h) => new Rect(w - SendRight, h - RowBottom, SendRect.width, SendRect.height);
        }

        public const int MaxLines = 100;

        /// <summary>Lịch sử chat giữ trong <c>ChatState.Lines</c> (cửa sổ Trò chuyện, mọi kênh): quá thì bỏ dòng cũ nhất. Game gốc chưa đo giới hạn
        /// [project đặt]; lớn hơn <see cref="MaxLines"/> của khung chat nhỏ để tab ít tin vẫn còn tin cũ.</summary>
        public const int HistoryLines = 200;
        public const float ColumnSpacing = 1.5f;
        public const float LineSize = 16;
        public static readonly Rect Column = new Rect(0, 0, 10, 18);
        public const float WrapLineSpacing = 0.88f;
    }
}
