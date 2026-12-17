using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#bảng-vật-phẩm-màu-và-bố-cục-theo-code-3011
    public static class HudItemInfoSpec
    {
        // docs/app/hud-windows.md#ô-vật-phẩm-bản-thân-túi-đồ
        public static class Slot
        {
            public const float Base = 48f;
            public static readonly Rect LockRect = new Rect(3, 3, 10, 12);
            public const string Broken = "unclassified/broken_heart";
            public const float BrokenW = 14, BrokenH = 12, BrokenInset = 3;
            public const float CornerInset = 3, CornerBoxH = 17, CornerSize = 14;
        }

        // docs/app/hud-windows.md#viền-động-theo-cấp-cường-hoá
        public static class Fx
        {
            public const string Glow = "unclassified/slotfx_glow_t", Frame = "unclassified/slotfx_frame_t";
            public const string Comet = "unclassified/slotfx_comet", Glint = "unclassified/slotfx_glint";
            public const float Size = 54, Inset = (Slot.Base - Size) / 2, GlintSize = 12;
            public const string Blaze = "SlotBlaze/";
            public const float BlazeSize = 72, BlazeInset = (Slot.Base - BlazeSize) / 2, MaskBleed = 10;
        }

        public const float IX = 20, IY = 20, IW = 360, IH = 380 - 110;
        public const float FrameW = IX * 2, FrameH = IY * 2 + ButtonsTop + ButtonH, AreaH = 494;
        public const float PhoneWidthShare = 0.82f;
        public const float Left = 14, Inset = Left * 2, NameTop = 14 + 54, NameH = 22, Step = 20;
        public static readonly Vector4 FrameSlice = new Vector4(20, 20, 20, 20);
        public static readonly Vector4 InnerSlice = new Vector4(14, 14, 14, 14);
        public const float CloseInset = 24, CloseY = -12, CloseSize = 36;
        public const string IconFrame = "ui/x1/slot_empty";
        public const float IconSize = 48, IconTop = 14;
        public const float ElementDy = 3, ElementSize = 15, ElementNameX = 35;
        public const float NameSize = 18, SepGap = 5, SepH = 1, LineGap = 10;
        public const float LineSize = 16, LineH = 20, QualityW = 200, DescH = 80;
        public const int RepairWarnPercent = 30;
        public const float ButtonH = 42, ButtonGap = 8, ButtonsTop = 6, ButtonPad = 30;
        public const float ProbeSize = 16, ProbeBox = 10;
        public static readonly Vector4 ButtonSlice = new Vector4(14, 14, 14, 14);
        public const float ButtonSize = 17;

        // docs/app/hud-windows.md#cộng-điểm-tiềm-năng-comgesqa
        public static class AddPoint
        {
            public const float LineH = 20, LineGap = 6, PaneExtra = 48, ContentPad = 18;
            public const int ContentLines = 5, DescLine = 3;
            public const float ContentH = ContentLines * LineH + ContentPad, PaneH = ContentH + PaneExtra;
        }
    }
}
