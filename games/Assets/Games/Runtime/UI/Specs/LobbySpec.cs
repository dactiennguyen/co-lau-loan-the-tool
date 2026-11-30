using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreenslobbylobbyscreencs
    public static class LobbySpec
    {
        public const float TopBarHeight = 72;
        public const int WhoFont = 24;
        public const float WhoInset = 24;
        public static readonly Vector2 StageSize = new Vector2(340, 420);
        public static readonly Vector2 StageOffset = new Vector2(-280, -30);
        public static readonly Vector2 MenuSize = new Vector2(460, 420);
        public const int MenuPadding = 28, MenuSpacing = 14;
        public static readonly Vector2 MenuPosition = new Vector2(220, -30);
        public const int InfoFont = 18;
        public const float InfoHeight = 150;
        public const int RowSpacing = 12, RowHeight = 52;
    }
}
