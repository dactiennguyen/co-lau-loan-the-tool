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

        public static readonly string[] ChannelIcons =
            { "ui/chat_ch_all", "ui/chat_ch_near", "ui/chat_ch_world", "ui/chat_ch_clan", "ui/chat_ch_private", "ui/chat_ch_system" };
    }
}
