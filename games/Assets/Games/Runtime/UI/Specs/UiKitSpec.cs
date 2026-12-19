using Games.Core.Common;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuikituikitcs
    public static class UiKitSpec
    {
        /// <summary>
        /// Tỉ lệ điểm ảnh tối thiểu để đo bề rộng chữ (<c>UiKit.TextWidth</c>) [project đặt, 13/12]. Phông động dựng chữ ở
        /// cỡ <c>fontSize × Canvas.scaleFactor</c> rồi làm tròn bước từng chữ theo điểm ảnh: đo ở tỉ lệ nhỏ thì hụt (mock dọc dựng
        /// cửa sổ lúc canvas còn tỉ lệ 0,37: "Giá: 1.800.000" đo 98 đơn vị thay vì 119, đồng tiền đè lên số). Đo ở tỉ lệ ≥ 4 thì sai
        /// dưới 1 % so với chữ vẽ ra ở tỉ lệ thật (~1,8–2,2 trên máy).
        /// </summary>
        public const float TextMeasureScale = 4;

        /// <summary>Phần bề rộng bớt đi khi đếm dòng (<c>UiKit.TextHeight</c>): bù sai số dưới 1 % giữa tỉ lệ đo và tỉ lệ vẽ [project đặt].</summary>
        public const float TextWrapSlack = 0.01f;

        public static class ThemeColors
        {
            public const uint Background = 0xFF14171F;
            public const uint Panel = 0xF21E232E;
            public const uint Field = 0xFF10131A;
            public const uint FieldBorder = 0xFF3A4255;
            public const uint Text = 0xFFECEFF4;
            public const uint Muted = 0xFF9AA3B5;
            public const uint Primary = Palette.Opaque | Palette.Kit.Primary;
            public const uint PrimaryText = 0xFF1A1206;
            public const uint Secondary = 0xFF2D3444;
            public const uint Danger = Palette.Opaque | Palette.Kit.Danger;
            public const uint Success = Palette.Opaque | Palette.Kit.Success;
        }

        public static class Fonts
        {
            public const string Builtin = "LegacyRuntime.ttf";
            public const string Fallback = "Arial.ttf";
        }

        public static class Shapes
        {
            public const int RoundedSize = 64, RoundedRadius = 14;
            public const int RoundedBorderPad = 2;
            public const int CircleSize = 64;
            public const float PixelsPerUnit = 100;
        }

        public static class Layout
        {
            public const int PanelPadding = 32;
            public const float PanelSpacing = 14;
            public const float RowSpacing = 12, RowHeight = 48;
            public const int LabelSize = 20;
        }

        public static class Buttons
        {
            public const float Height = 52;
            public const int LabelSize = 20;
            public static readonly Color Highlighted = new Color(1.08f, 1.08f, 1.08f, 1);
            public static readonly Color Pressed = new Color(0.85f, 0.85f, 0.85f, 1);
            public static readonly Color Disabled = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            public const float FadeDuration = 0.08f;
            public const int LinkSize = 18;
            public const float LinkHeight = 32;
        }

        public static class Toggle
        {
            public const float RowSpacing = 10, RowHeight = 32;
            public const float BoxSize = 26;
            public const float CheckInset = 6;
            public const int LabelSize = 18;
        }

        public static class Dropdown
        {
            public const int FontSize = 20;
            public const string ArrowGlyph = "▾";
            public const float TemplateHeight = 220;
            public const int ItemPad = 14;
        }

        public static class Input
        {
            public const int FontSize = 20;
            public static readonly Vector2 Padding = new Vector2(16, 6);
            public static readonly Color Selection = new Color(0.3f, 0.5f, 0.9f, 0.3f);
            public const float DefaultHeight = 52;
            public const float DefaultSelectionAlpha = 0.35f;
        }

        public static class Frames
        {
            public const float Seconds = 0.08f;
            public const float MinSeconds = 0.01f;
        }

        public static class Scroll
        {
            public const float Spacing = 8;
            public const int Padding = 8;
            public const float TrackAlpha = 0.15f;
            public static readonly Vector2 TrackSize = new Vector2(8, -8);
            public static readonly Vector2 TrackOffset = new Vector2(-2, 0);
            public const float Sensitivity = 30;
            public const float ScrollbarSpacing = 4;
        }

        public static class Slider
        {
            public const float Knob = 28, Bar = 10;
            public const float Height = 32;
        }
    }
}
