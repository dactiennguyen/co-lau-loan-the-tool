using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#bảo-mật [project đặt: game gốc không có]. Đơn vị sân khấu; ngang và dọc cùng một khung.
    public static class HudSecuritySpec
    {
        public const float W = 460, H = 384;
        const float CardX = 16, CardW = W - 2 * CardX, Pad = 14;

        public const float HeadSize = 16, TextSize = 15, NoteSize = 14, ButtonSize = 15;
        public static readonly Rect Head = new Rect(Pad, 10, 220, 20);

        public static class Gmail
        {
            const float ButtonW = 116, ButtonH = 30;
            public static readonly Rect Card = new Rect(CardX, 46, CardW, 88);
            public static readonly Rect Address = new Rect(Pad, 34, 270, 20);
            public static readonly Rect Status = new Rect(Pad, 58, 270, 18);
            public static readonly Rect Verify = new Rect(CardW - Pad - ButtonW, 10, ButtonW, ButtonH);
            public static readonly Rect Change = new Rect(CardW - Pad - ButtonW, 48, ButtonW, ButtonH);
        }

        public static class Password
        {
            public static readonly Rect Card = new Rect(CardX, 142, CardW, 226);
            const float RowY = 38, RowStep = 38, FieldH = 32, LabelW = 136;
            public static readonly Rect Message = new Rect(Pad, RowY + 3 * RowStep, CardW - 2 * Pad, 20);
            public static readonly Rect Save = new Rect((CardW - 160) / 2, RowY + 3 * RowStep + 26, 160, 36);

            public static Rect Label(int row) => new Rect(Pad, RowY + row * RowStep, LabelW, FieldH);
            public static Rect Field(int row) => new Rect(Pad + LabelW, RowY + row * RowStep, CardW - 2 * Pad - LabelW, FieldH);
        }

        public static Rect Box((int w, int h) stage, bool portrait) =>
            portrait ? HudPortraitDialogSpec.Box(W, H, stage.w, stage.h) : new Rect((HudStageSpec.Width - W) / 2, (HudStageSpec.Height - H) / 2, W, H);
    }
}
