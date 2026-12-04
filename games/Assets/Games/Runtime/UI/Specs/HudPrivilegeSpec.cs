using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#đặc-quyền-comgesqfn
    public static class HudPrivilegeSpec
    {
        public const float Pad = 12, Gap = 8, Top = 40 + 32 + 12;
        public const float ContentW = HudStageSpec.Width - 2 * Pad;
        public const float ListMaxW = 330, ListRatio = 0.42f;
        public const float BodyH = HudStageSpec.Height - 76 - 60;
        public const float BottomGap = 4, BottomH = 36, ClaimAllW = 140;
        public const float PanelInset = 14;

        public static float InfoW(float contentW) => Mathf.Min(ListMaxW, (int)(contentW * ListRatio));

        // docs/app/hud-windows.md#đặc-quyền-comgesqfn
        public static class Info
        {
            public const float TitleSize = 24, DescSize = 24, EndSize = 16, StatusSize = 14;
            public const float DescGap = 8, BarGap = 8, EndGap = 12, StatusGap = 8;
            public const float BarW = 202, BarH = 22, FillDy = 1, BarTextSize = 14;
            public const string Trough = "ui/x1/hud_bar_trough", Fill = "ui/x1/hud_bar_gold";
            public const float LineH = 20;
        }

        // docs/app/hud-windows.md#đặc-quyền-comgesqfn
        public static class Row
        {
            public const float H = 62, Gap = 6;
            public const float PadX = 14, PadY = 6;
            public const float TitleW = 120, TitleSize = 16;
            public const float Cell = 48, CellGap = 2, Dim = 0.45f;
            public const float StatusW = 108, StatusH = 36, NotReachedSize = 14;
            public const string Card = "ui/x1/row_card";
            public static readonly Vector4 Slice = new Vector4(14, 14, 14, 14);
            public const string Stamp = "unclassified/stamp_claimed";
            public const float StampW = 80, StampH = 44;
        }

        public const float EmptySize = 16;

        /// <summary>Khi dọc: hàm dựng Java <c>com.g.e.sqfn</c> nhánh <c>sqo.g</c> (khung W × H, lề trái 0, Stack W × (H − 76)) và
        /// <c>com.g.t.sqs(w, h)</c>: <c>com.g.t.sqfn.a(w − 24)</c> 0x3904240 (giả lập: đúng khi &lt; 640) chọn bố cục hẹp: bảng trái
        /// (w − 24) × 170 rồi danh sách (w − 24) × (h − 238) padTop 8.</summary>
        public static class Portrait
        {
            public const float InfoH = 170, ListCut = 238;
            public static float ContentW(float stageW) => stageW - 2 * Pad;
            public static float BodyH(float stageH) => stageH - 76 - 60;
            public static float ListY => Top + InfoH + Gap;
            public static float ListH(float stageH) => stageH - 76 - ListCut;
        }
    }
}
