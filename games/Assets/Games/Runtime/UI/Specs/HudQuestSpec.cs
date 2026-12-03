using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudquestcs
    public static class HudQuestSpec
    {
        public static readonly Rect Root = new Rect(0, 150, 290, 140);
        public static readonly Rect Body = new Rect(0, 0, 290, 140);
        public const float CollapseShift = 260;
        public static readonly Rect Backing = new Rect(26, 29, 234, 106);

        public const float MainTabX = 30, SideTabX = 112;
        public const float TabY = 7, TabW = 72, TabH = 22;
        public const string TabActive = "unclassified/quest-tab-active", TabInactive = "unclassified/quest-tab-inactive";
        public static readonly Vector4 TabSlice = new Vector4(10, 10, 4.5f, 0);
        public const float TabLabelSize = 14;

        public const float TitleSize = 16, GoalSize = 14, HintSize = 14;
        public static readonly Rect Title = new Rect(28, 29, 250, 21);
        public static readonly Rect Goal = new Rect(30, 48, 250, 18);
        public static readonly Rect Hint = new Rect(30, 65, 250, 18);
        public const string HintIdle = "Ấn để tìm đường", HintFinding = "Đang tìm đường...";
        public static readonly Rect Tap = new Rect(0, 29, 260, 106);

        public const string Arrow = "unclassified/menu-tamgiac";
        public static readonly Rect ArrowRect = new Rect(0, 29, 26, 40);
        public static readonly Rect ToggleZone = new Rect(ArrowRect.x, ArrowRect.y, ArrowRect.height, ArrowRect.height);
        public static readonly Rect ToggleEdge = new Rect(ArrowRect.xMax, ToggleZone.y, ToggleZone.xMax - ArrowRect.xMax, ToggleZone.height);
    }
}
