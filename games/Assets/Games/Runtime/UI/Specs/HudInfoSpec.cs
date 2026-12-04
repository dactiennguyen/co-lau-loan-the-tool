using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#khung-nhân-vật-góc-trên-trái
    public static class HudInfoSpec
    {
        public const float X = 6, Y = 4;

        public static readonly Rect Root = new Rect(0, 0, 260, 92);

        public const string Panel = "ui/hud_panel";
        public static readonly Rect PanelRect = new Rect(X + 70, Y + 20, 178, 52);

        public const string Trough = "ui/hud_bar_trough";
        public static readonly Rect HpTrough = new Rect(X + 82, Y + 26, 156, 18);
        public const string HpLag = "ui/hud_bar_fill_lag", HpFill = "ui/hud_bar_fill_hp";
        public static readonly Vector4 HpSlice = new Vector4(6, 6, 0, 0);
        public static readonly Rect HpBar = new Rect(X + 85, Y + 29, 150, 12);
        public const int HpBarMin = 12;
        public const int LagHold = 12, LagStep = 3;
        public static readonly Vector4 ExpTroughSlice = new Vector4(9, 9, 0, 0);
        public static readonly Rect ExpTrough = new Rect(X + 82, Y + 48, 148, 14);
        public const string ExpFill = "ui/hud_bar_fill_exp";
        public static readonly Vector4 ExpSlice = new Vector4(4, 4, 0, 0);
        public static readonly Rect ExpBar = new Rect(X + 85, Y + 51, 142, 8);
        public const int ExpBarMin = 8;
        public const int PerMille = 1000, PercentDigits = 10;

        public const float BarTextSize = 14.2f, BarTextOutline = 1.3f;
        public static readonly Rect HpText = new Rect(X + 110, Y + 26, 100, 18);
        public static readonly Rect ExpText = new Rect(X + 110, Y + 48, 100, 14);

        public const string PortraitBg = "ui/hud_portrait_bg";
        public static readonly Rect PortraitBox = new Rect(X + 10, Y + 8, 56, 56);
        public const float CaptureLeft = 24.5f, CaptureTop = -4f, CaptureSize = 50f, CircleRadius = 27f;
        public const int CaptureMotion = 0, CaptureStep = 0, CaptureLayers = 4;
        public const bool CaptureMirrored = true;

        // docs/app/texture-filter.md#ảnh-dựng-lúc-chạy
        public static class Capture
        {
            public const int Base = 56, AssetTier = 2, Pixels = Base * AssetTier, Layer = 5;
            public const FilterMode Filter = FilterMode.Bilinear;
        }
        public const string Fallback = "ui/hud_portrait_fallback";
        public static readonly Rect FallbackRect = new Rect(X + 38 - 30, Y + 36 - 30, 60, 60);
        public const string Ring = "ui/hud_portrait_ring";
        public static readonly Rect RingRect = new Rect(X + 2, Y, 72, 72);

        public const string LevelBadge = "ui/hud_level_badge";
        public static readonly Rect LevelBadgeRect = new Rect(X + 38 - 32, Y + 72 - 13, 64, 26);
        public const float LevelSize = 13;
        public static readonly Rect LevelText = new Rect(X + 38 - 20, Y + 72 - 9, 40, 18);

        public const float NameSize = 14, NameMaxWidth = 158;
        public const string NameEllipsis = "...";

        public const string Broken = "ui/hud_broken_equip";
        public static readonly Rect BrokenRect = new Rect(X + 60, Y + 52, 20, 18);

        public static readonly Rect TapArea = new Rect(X, Y, 248, 100);
        public const float TapNotch = 80;

        // docs/app/hud-windows.md#khung-chân-dung-thứ-hai
        public static class Selected
        {
            public const int Half = 248, RightGap = 548, MinX = 256;
            public const float Y = HudInfoSpec.Y;
            // docs/remake/portrait-mode.md#khung-chân-dung-thứ-hai-khi-dọc: sql.e() = sqi.a(sqo.h, sqo.g) (0x1cc0db0) trả W − 254 khi dọc,
            // sql.g() = sqi.a(sqo.g) (0x1cc106c) + squ.e() trả 290 khi dọc (giả lập 03/12: 500 → 246, 1068 → 814, 983 → 729).
            public const int PortraitRightGap = 254;
            public const float PortraitY = 290;
            public const float NoExpShift = 11;
            public const bool Mirrored = false;
            // docs/app/player-menu-ui.md#chạm-để-mở-menu: sql.a(IIII) 0x1d4b054 bỏ góc dưới phải dy ≥ 76, dx > 73 của khung 248 × 100.
            public const float TapNotchTop = 76, TapNotchLeft = 73;
        }

        // docs/app/hud-windows.md#còn-mở-khung-nhân-vật
        public static class Open
        {
            public static readonly Rect NameText = new Rect(X + 86, Y + 2, NameMaxWidth, 18);
        }
    }
}
