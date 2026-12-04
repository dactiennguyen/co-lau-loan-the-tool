using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuikituikitdialogscs
    public static class DialogSpec
    {
        public const float DimAlpha = 0.45f;
        public static readonly Vector2 Size = new Vector2(758, 167);
        public static readonly Vector2 ButtonSize = new Vector2(117, 40);
        public const int TitleFont = 22, BodyFont = 19, ButtonFont = 19;
        public const uint BoxColor = 0xF2F5FA;
        public const uint TextColor = 0x1A244A;
        public const float TitleTop = 14, TitleHeight = 32;
        public const float BodyLeft = 24, BodyTop = 50, BodyWidthTrim = 48, BodyHeight = 60;
        public const float ButtonGap = 24;
        public const float ButtonBottom = 14;
        public static string Yes => L.T("common.button.agree");
        public static string No => L.T("common.button.cancel");

        public static class Notice
        {
            public static string Close => L.T("common.button.close");
            public const float Pad = 10 + 5, BodyW = 600, ButtonW = 100, ButtonH = 36;
            public const int TitleFont = 18;
            public const float TitleHeight = 30;
            public const int BodyFont = 16;
            public const float BodyMaxHeight = 400;
            public const float TitleGap = 6, ButtonGap = 10;
            public const string Frame = "ui/x1/window_bg";
            public const int FrameBorder = 30;
            public const int ButtonBorder = 14;
            public const int ButtonFont = 16;
            public const float ButtonOutline = 1;
        }

        // docs/app/battle-screen.md#hộp-đầu-hàng
        public static class Ask
        {
            public static string Yes => L.T("common.button.ok");
            public static string No => L.T("common.button.cancel");
            public const float ButtonSide = 10;
            public const float DialogPad = 10, Space = 6, TablePad = 5, ButtonTop = 10;
            public const float BodyMax = 600, BodyMin = 100, BodyMargin = 60;
            public const float ButtonMin = 100, ButtonExtra = 24, ButtonH = 36, ButtonPad = 14;
            public const float FrameMin = 100;
            public const float YesUp = 124, YesDown = 105, NoUp = 110, NoDown = 98;
            public const string YesDownKey = "ui/x1/btn_blue_pressed", NoDownKey = "ui/x1/btn_gray_pressed";
            public const KeyCode FocusYes = KeyCode.LeftArrow, FocusNo = KeyCode.RightArrow, Enter = KeyCode.Return, PadEnter = KeyCode.KeypadEnter;

            // docs/app/battle-screen.md#hộp-đầu-hàng
            public static class Font
            {
                public const float Size = 16, Base = 48;
                public const float CapHeight = 35, Descent = -8, LineHeight = 50;
            }
        }

        /// <summary>
        /// Hộp chờ <c>com.g.e.sqjk</c> (hàm dựng Java, docs/app/loading-screen.md): Dialog kiểu <c>default</c> (nền
        /// <c>window_bg</c>), modal, không tiêu đề, không làm tối nền; hàng 1 vòng sao <c>com.g.t.sqbt</c> 45 × 45; hàng 2 chữ
        /// <c>lb-white-18</c> tô <c>sqb.p</c> (navy), căn giữa, rộng 260, cách trên 12; bảng pad 6, Dialog pad 10; nằm giữa màn.
        /// </summary>
        public static class Wait
        {
            public static string Text => L.T("common.text.please_wait");
            public const float DialogPad = 10, TablePad = 6;
            /// <summary>Ô vòng quay <c>com.g.t.sqbt</c> 45 × 45; tâm (22, 22) tính từ góc trên trái
            /// (<c>floor(x + (w − 1)/2)</c>, <c>floor(y + (h + 1)/2)</c> trong toạ độ y lên của libGDX).</summary>
            public const float Spinner = 45;
            public const int SpinnerCentre = 22;
            /// <summary>Tấm 9212 vẽ ở divisor 2 (<c>sqdx.a</c> trong <c>sqbt.draw</c>, REA 02/12).</summary>
            public const int SpinnerDivisor = 2;
            public const float LabelTop = 12, LabelWidth = 260;
            public const int LabelFont = 18;
        }

        public static class Loading
        {
            public static string Text => L.T("common.text.loading");
            public const float DimAlpha = 0.35f;
            public static readonly Vector2 SpinnerSize = new Vector2(56, 56), SpinnerOffset = new Vector2(0, 16);
            public const int Dots = 8;
            public const float DotAlphaMin = 0.25f, DotAlphaRange = 0.75f;
            public static readonly Vector2 DotSize = new Vector2(10, 10);
            public const float DotRadius = 22;
            public const int TextFont = 19;
            public static readonly Vector2 TextSize = new Vector2(600, 30), TextOffset = new Vector2(0, -32);
            public const float DegreesPerSecond = -360;
        }
    }
}
