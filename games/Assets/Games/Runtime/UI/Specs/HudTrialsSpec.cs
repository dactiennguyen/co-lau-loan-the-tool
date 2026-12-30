using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Cửa sổ Thập Nhị Ải (docs/remake/thap-nhi-ai-plan.md) [project đặt]: danh sách ải và lượt leo đang chạy; màn ngang hai cột, màn dọc ải ở trên.
    /// Toạ độ tính từ góc khung; các ô trong một hàng tính từ góc hàng.
    /// </summary>
    public static class HudTrialsSpec
    {
        const float PadX = HudPortraitDialogSpec.PadX, PadTop = HudPortraitDialogSpec.PadTop, PadBottom = HudPortraitDialogSpec.PadBottom;

        public sealed class Layout
        {
            public float W, H, RowH, RowStep;
            public Rect Gates, Run;

            public static Layout Now => StageMode.Portrait ? Portrait : Landscape;

            internal static readonly Layout Landscape = new Layout
            {
                W = 800, H = 456, RowH = 58, RowStep = 63,
                Gates = new Rect(PadX, PadTop + 6, 400, 378), Run = new Rect(PadX + 412, PadTop + 6, 348, 378),
            };

            internal static readonly Layout Portrait = new Layout
            {
                W = 480, H = PadTop + 4 + 324 + 10 + 378 + PadBottom, RowH = 50, RowStep = 54,
                Gates = new Rect(PadX, PadTop + 4, 440, 324), Run = new Rect(PadX, PadTop + 4 + 324 + 10, 440, 378),
            };
        }

        public const float NameSize = 15, SmallSize = 12, BodySize = 13, HeadSize = 16;

        /// <summary>Một hàng ải: số ải, tên và chiêu, viên Đỡ và Phản.</summary>
        public const float NumberW = 38, TextX = 44, GemSize = 24, GemStep = 25, TagW = 34;
        public static float GuardX(float w) => w - 2 * (TagW + 2 * GemStep) - 14;
        public static float CounterX(float w) => w - (TagW + 2 * GemStep) - 6;

        /// <summary>Phần lượt leo: tiêu đề, thanh máu, tiêu đề các ô, ba ô, dòng thẻ trên tay, hàng nút, ô Tự leo.</summary>
        public const float StatusH = 22, BarY = 26, BarH = 18, HeadY = 52, HeadH = 20, TilesY = 76, TileH = 60, TileStep = 65, HandY = 272, HandH = 18;
        public const float ButtonY = 298, ButtonH = 40, ButtonW = 150, ClimbY = 348, TileName = 20;

        public static readonly Color BarBack = UiColor.Of(0x3a2b2b), BarFill = UiColor.Of(0xd5413a);
        public static readonly Color GuardInk = UiColor.Of(0x1f6fd0), CounterInk = UiColor.Of(0xc8620a), DoneInk = UiColor.Of(0x2f8f3a), BadInk = UiColor.Of(0xc0392b);

        public static string Title => L.T("trials.window.title");
        public static string Gate(int n) => L.F("trials.window.gate", ("n", n));
        public static string Blow(string name, int percent) => L.F("trials.window.blow", ("name", name), ("percent", percent));
        public static string Passed => L.T("trials.window.passed");
        public static string Health(int percent) => L.F("trials.window.health", ("percent", percent));
        public static string Hand(string cards) => L.F("trials.window.hand", ("cards", cards));
        public static string Enter(int gate) => L.F("trials.window.enter", ("n", gate));
    }
}
