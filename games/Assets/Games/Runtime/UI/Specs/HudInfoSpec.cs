using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudinfocs
    public static class HudInfoSpec
    {
        public const float X = 6, Y = 4;

        public static readonly Rect Root = new Rect(0, 0, 260, 92);

        public const string Panel = "ui/hud_panel";
        public static readonly Rect PanelRect = new Rect(X + 70, Y + 20, 178, 52);

        public const string Trough = "ui/hud_bar_trough";
        public static readonly Rect HpTrough = new Rect(X + 83, Y + 26, 156, 18);
        public const string HpLag = "ui/hud_bar_fill_lag", HpFill = "ui/hud_bar_fill_hp";
        public static readonly Rect HpBar = new Rect(X + 86, Y + 29, 150, 12);
        public static readonly Vector4 ExpTroughSlice = new Vector4(9, 9, 0, 0);
        public static readonly Rect ExpTrough = new Rect(X + 83, Y + 48, 148, 14);
        public const string ExpFill = "ui/hud_bar_fill_exp";
        public static readonly Rect ExpBar = new Rect(X + 86, Y + 51, 142, 8);

        public const float BarTextSize = 14.2f, BarTextOutline = 1.3f;
        public static readonly Rect HpText = new Rect(X + 110, Y + 26, 100, 18);
        public static readonly Rect ExpText = new Rect(X + 110, Y + 48, 100, 14);

        public const string PortraitBg = "ui/hud_portrait_bg";
        public static readonly Rect PortraitBgRect = new Rect(X + 38 - 28, Y + 36 - 28, 56, 56);
        public static readonly Rect PortraitMask = new Rect(X + 38 - 29, Y + 36 - 29, 58, 58);
        public const string Fallback = "ui/hud_portrait_fallback";
        public static readonly Rect FallbackRect = new Rect(-1, -1, 60, 60);
        public const string Ring = "ui/hud_portrait_ring";
        public static readonly Rect RingRect = new Rect(X + 2, Y, 72, 72);

        public const string LevelBadge = "ui/hud_level_badge";
        public static readonly Rect LevelBadgeRect = new Rect(X + 38 - 32, Y + 72 - 13, 64, 26);
        public const float LevelSize = 13;
        public static readonly Rect LevelText = new Rect(X + 38 - 20, Y + 72 - 9, 40, 18);

        public const float NameSize = 14;
        public static readonly Rect NameText = new Rect(X + 86, Y + 2, 150, 18);

        public const string Broken = "ui/hud_broken_equip";
        public static readonly Rect BrokenRect = new Rect(X + 60, Y + 52, 20, 18);

        public static readonly Rect Tap = new Rect(X, Y, 248, 86);

        public const float PortraitZoom = 1.0f;
        public static readonly Vector2 PortraitFoot = new Vector2(12, -96);
    }
}
