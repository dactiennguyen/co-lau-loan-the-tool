using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#nhóm-b-thế-giới-cộng-đồng-bảo-các-bxh-cẩm-nang-các-tab-phúc-lợi
    public static class HudGroupBSpec
    {
        // docs/app/hud-windows.md#bảng-màu-nhóm-b
        public static class Colors
        {
            public static readonly Color GdxGray = new Color(0.5f, 0.5f, 0.5f, 1);
            public static readonly Color GdxDarkGray = new Color(0.25f, 0.25f, 0.25f, 1);
        }

        public const string ItemIconPrefix = "items/i";
        public const string CheckOn = "ui/x1/checkbox_on", CheckOff = "ui/x1/checkbox_off";
        public const string RowCard = "ui/x1/row_card";
        public const string SlotLocked = "ui/x1/slot_locked";

        public static class Input
        {
            public const string Key = "ui/x1/input_bg";
            public const float Slice = 6;
            public const float FontSize = 16;
            public const float PadX = 8, PadY = 4;
        }

        public static class VScroll
        {
            public const string Track = "ui/x1/scroll_track_v", Knob = "ui/x1/scroll_knob_v";
            public static readonly Vector4 Slice = new Vector4(7, 7, 8, 8);
            public const float Width = 15, KnobH = 24;
        }

        public static class ItemCell
        {
            public const float IconInset = 0.1f, IconScale = 0.8f;
            public const float NameSize = 10, NamePad = 2;
            public const float QuantitySize = 14, QuantityInsetX = 3, QuantityInsetY = 1;
            public const string Lock = "unclassified/lock2";
            public static readonly Rect LockRect = new Rect(2, 1, 10, 12);
        }

        public static class IconTab
        {
            public const float IconSize = 18, Gap = 5, LabelPad = 4;
        }
    }
}
