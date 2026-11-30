using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#bảng-vật-phẩm-màu-và-bố-cục-theo-code-3011
    public static class HudItemInfoSpec
    {
        // docs/app/hud-windows.md#bảng-vật-phẩm-màu-và-bố-cục-theo-code-3011
        public static class Slot
        {
            public const string Card = "ui/x1/row_card", Lock = "unclassified/lock2";
            public const float Base = 48f;
            public const float NameSize = 10, NamePad = 2;
            public static readonly Rect LockRect = new Rect(3, 1, 10, 12);
            public const float QtySize = 14, QtyInsetX = 3, QtyInsetY = 1;
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudmockcs
        public static class Equip
        {
            public const int Rows = 5;
            public const float LeftX = 29f, RightX = 209f, Top = 70, Step = 49.5f, Size = 47;
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudmockcs
        public static class Bag
        {
            public const int Cells = 50, Columns = 10;
            public const float X = 314.4f, Y = 91.3f, Step = 49.4f, Size = 46;
        }

        public const float W = 400, H = 358, X = (HudStageSpec.Width - W) / 2, Y = (494 - H) / 2;
        public const float IX = 20, IY = 20, IW = 360, IH = 270;
        public const float Left = 14, Width = IW - 28, NameTop = 14 + 54, NameH = 22, Step = 20;
        public const string Frame = "ui/x1/panel_plain";
        public static readonly Vector4 FrameSlice = new Vector4(20, 20, 20, 20);
        public const string Inner = "ui/x1/panel_list";
        public static readonly Vector4 InnerSlice = new Vector4(14, 14, 14, 14);
        public const string Close = "ui/x1/btn_close";
        public const float CloseInset = 24, CloseY = -12, CloseSize = 36;
        public const string IconFrame = "ui/x1/slot_empty";
        public const float IconSize = 48, IconTop = 14;
        public const string Elements = "unclassified/elementsicon";
        public const int ElementCells = 4;
        public const float ElementDy = 3, ElementSize = 15, ElementNameX = 35;
        public const float NameSize = 18, SepGap = 5, SepH = 1, LineGap = 10;
        public const float LineSize = 16, LineH = 20, QualityW = 200, DescH = 80;
        public const int MaxQuality = 3, RepairWarnPercent = 30;
        public static readonly int[] UsableTypes = { 20, 23, 24, 29 };
        public const float ButtonH = 42, ButtonGap = 8, ButtonsTop = 6, ButtonPad = 30;
        public const float ProbeSize = 16, ProbeBox = 10;
        public const string Button = "ui/x1/btn_blue";
        public static readonly Vector4 ButtonSlice = new Vector4(14, 14, 14, 14);
        public const float ButtonSize = 17;
    }
}
