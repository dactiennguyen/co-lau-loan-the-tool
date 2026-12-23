using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs: số đo chép từ HudPanels.cs cũ, nay dùng ở ZoneWindow.cs
    public static class HudZoneSpec
    {
        public static readonly Rect Box = new Rect(316, 78, 435, 335);
        public static readonly Vector4 Grow = new Vector4(2, 0, 3, 4);
        public static readonly Rect Map = new Rect(17.6f, 49, 250, 20);
        public static readonly Rect Current = new Rect(217.6f, 49, 200, 20);
        public const float LabelSize = 16;
        public static readonly Rect Inner = new Rect(19.8f, 69.8f, 397.8f, 246.6f);
        public const int Columns = 2;
        public const float CellXEven = 12.2f, CellXOdd = 206.7f, CellTop = 12.9f, CellStep = 54;
        public const float CellW = 175.6f, CellH = 46.7f;
        public const string NumberBox = "ui/x1/slot_zone";
        public static readonly Rect Number = new Rect(0, 0, 48, 46.7f);
        public const float NumberSize = 18;
        public static readonly Rect Population = new Rect(54, 0, 120, 46.7f);
        public const int FullStatus = 2;
        public const string FullOpen = "<color=#ff0000>", FullClose = "</color>";
    }
}
