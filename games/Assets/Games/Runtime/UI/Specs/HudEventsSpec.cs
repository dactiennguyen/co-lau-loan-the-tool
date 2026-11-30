using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs
    public static class HudEventsSpec
    {
        public static readonly Rect Box = new Rect(288, 78, 491, 335);
        public static readonly Vector4 Grow = new Vector4(2, -1, 2, 3);
        public static readonly Rect Cards = new Rect(19, 45, 199, 199);
        public static readonly Rect Info = new Rect(224.5f, 45, 246.5f, 199);
        public static readonly Rect Text = new Rect(240, 110, 215, 60);
        public const float TextSize = 16;
        public const int Rows = 3, Columns = 3;
        public const float CardX = 36.7f, CardStepX = 56.7f, CardY = 64, CardStepY = 56.2f, CardSize = 48;
        public const string Card = "ui/x1/row_card", Mark = "unclassified/quest";
        public static readonly Rect MarkRect = new Rect(9, 3.5f, 30, 41);
        public static readonly Rect Flips = new Rect(0, 250, 491, 22);
        public static readonly Rect Choose = new Rect(111, 276.4f, 127, 37.6f);
        public static readonly Rect Flip10 = new Rect(251, 276.4f, 127, 37.6f);
    }
}
