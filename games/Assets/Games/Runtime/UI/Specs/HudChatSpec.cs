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
        public const float ButtonPanelWidth = 464, ButtonGap = 8, ButtonMinX = 305;

        public const int MaxLines = 100;
        public const float ColumnSpacing = 1.5f;
        public const float LineSize = 16;
        public static readonly Rect Column = new Rect(0, 0, 10, 18);
        public const float WrapLineSpacing = 0.88f;
    }
}
