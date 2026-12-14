using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>Hộp xác minh Gmail lúc đăng nhập [project đặt, chủ game 14/12]: khung của màn Đăng ký, nút của màn Đăng nhập; đơn vị khung vẽ
    /// 600 cao như hai màn đó. Vừa cả màn dọc (rộng 600).</summary>
    public static class EmailVerifySpec
    {
        public const float W = 500;
        public static readonly Vector2 PanelSize = new Vector2(W, 388);
        public static readonly Rect Title = new Rect(108, -7, 284, 48);
        public static readonly Rect Close = new Rect(W - 42, 0, 42, 42);

        public static readonly Rect Intro = new Rect(30, 62, W - 60, 24);
        public static readonly Rect Gmail = new Rect(30, 88, W - 60, 40);

        public const int Digits = 6;
        public static readonly Vector2 Box = new Vector2(54, 60);
        public const float BoxGap = 10, BoxY = 144;
        public static Rect Boxes(int n) => new Rect((W - RowWidth(n)) / 2, BoxY, RowWidth(n), Box.y);
        public static float RowWidth(int n) => n * Box.x + (n - 1) * BoxGap;

        public static readonly Rect Message = new Rect(30, 212, W - 60, 46);
        public static readonly Rect Send = new Rect(76, 266, 168, 50);
        public static readonly Rect Submit = new Rect(256, 266, 168, 50);
        public static readonly Rect Help = new Rect(30, 320, W - 60, 22);
        public static readonly Rect Later = new Rect(150, 342, W - 300, 28);

        public const int IntroFont = 17, GmailFont = 24, DigitFont = 30, MessageFont = 16, HelpFont = 15, LinkFont = 17;
        /// <summary>Ô sẽ nhận số kế tiếp.</summary>
        public static readonly Color ActiveBox = new Color(0.72f, 0.88f, 1f);
    }
}
