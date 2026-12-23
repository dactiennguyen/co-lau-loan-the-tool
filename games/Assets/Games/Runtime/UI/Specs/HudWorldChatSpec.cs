using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#thế-giới-cửa-sổ-trò-chuyện
    public static class HudWorldChatSpec
    {
        public static readonly Rect Box = new Rect(157, 14, 754, 463);
        public const float ListX = 17.8f, ListY = 83, ListW = 718, ListH = 280;
        public const float RowsX = 6, RowsY = 4, RowsInset = 12, RowsH = 272;
        public const float EmptyY = -10, EmptySize = 16;
        public const float BarX = 18.4f, BarY = 375, BarH = 19;
        public const int InputMax = 100;
        public const float InputY = 407, InputW = 620.6f, InputH = 38;
        public const float FontSize = 16;
        public static readonly Rect Send = new Rect(648.4f, 408, 87, 37);
        public const float LineX = 4, LineInset = 24, LineH = 20, LineGap = 2;
        public const float CheckSize = 19;
        public const float CheckLabelSize = 14;
        public static readonly Rect CheckLabel = new Rect(25.6f, -3, 320, 25);
        public const float TabX = 23.4f, TabStep = 117.8f, TabY = 46, TabW = 114, TabH = 30;

        // docs/remake/portrait-mode.md#cửa-sổ: com.g.e.sqkb.b 1.1.2 0x2e19360 giả lập khi sqo.g (stage 500 × 1068): rộng nội dung = sqo.h − 20 − 20,
        // hàng tab ScrollPane 460 × 34, danh sách 460 × max(300, sqo.i − 368) padTop 4, hàng ô ẩn cao 28 padTop 6, hàng nhập 460 × 40 padTop 8
        // (ô nhập + Gửi 90 × 40, padRight 8). Frida P-chat-open.tw.log: khung 0, 89, 500 × 884; tab 116 × 32 ở x 20 + 118n, y 134; danh sách
        // v.sqbn lùi 14; CheckBox ảnh 24 ở (20, 879), nhãn (44, 883) 203 × 16; TextField (20, 913) 362 × 40, Gửi (390, 913) 90 × 40.
        public static class Portrait
        {
            public const float W = 500, X = 20, ContentW = W - 40, TabsY = 44, TabsH = 34, ListTop = TabsY + TabsH + 4, ListMin = 300, ListLess = 368;
            public const float TabStep = 118, TabY = 1, TabW = 116, TabH = 32, RowsInset = 14;
            public const float BarGap = 6, BarH = 28, InputGap = 8, InputH = 40, SendW = 90, SendGap = 8, Bottom = 20;
            public const float CheckSize = 24, CheckY = 2;
            public static readonly Rect CheckLabel = new Rect(24, 6, 203, 16);

            public static float ListH(float stageH) => Mathf.Max(ListMin, stageH - ListLess);
            public static float H(float stageH) => ListTop + ListH(stageH) + BarGap + BarH + InputGap + InputH + Bottom;
            public static float BarY(float stageH) => ListTop + ListH(stageH) + BarGap;
            public static float InputY(float stageH) => BarY(stageH) + BarH + InputGap;
        }

        public static readonly string[] ChannelIcons =
            { "ui/chat_ch_all", "ui/chat_ch_near", "ui/chat_ch_world", "ui/chat_ch_clan", "ui/chat_ch_private", "ui/chat_ch_system" };
    }
}
