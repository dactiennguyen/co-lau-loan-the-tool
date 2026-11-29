using UnityEngine;

namespace Games.UI
{
    public static partial class UiSpec
    {
        public static class Login
        {
            // panel-login-3.png đã gồm thẻ tiêu đề cao 12 đơn vị ở trên thân khung.
            public const float ArtworkTop = 12;
            public static readonly Vector2 ArtworkPanelSize = new Vector2(455, 357);
            public static readonly Vector2 ArtworkPanelOffset = new Vector2(0, 1);
            public static readonly Rect ArtworkTitle = new Rect(92.5f, 2, 270, 31);
            /// <summary>Khung đăng nhập 455×345, giữa màn, lệch xuống 5.</summary>
            public static readonly Vector2 PanelSize = new Vector2(455, 345);
            public static readonly Vector2 PanelOffset = new Vector2(0, -5);
            /// <summary>Thẻ tiêu đề "ĐĂNG NHẬP" nằm vắt trên mép trên của khung.</summary>
            public static readonly Rect Title = new Rect(92.5f, -12, 270, 33);
            public static readonly Rect Username = new Rect(31, 36, 393, 45);
            /// <summary>Ước lượng (bị che): ngay dưới ô tài khoản, cùng cỡ.</summary>
            public static readonly Rect Password = new Rect(31, 95, 393, 45);
            /// <summary>Ước lượng (bị che).</summary>
            public static readonly Rect Remember = new Rect(33, 155, 300, 25);
            public static readonly Rect LoginButton = new Rect(58, 242, 159, 41);
            public static readonly Rect RegisterButton = new Rect(238, 242, 159, 41);
            public static readonly Rect AgreeBox = new Rect(33, 289, 25, 25);
            public static readonly Rect AgreeText = new Rect(62, 285, 370, 42);

            public const int TitleFont = 21, InputFont = 21, ButtonFont = 21, TextFont = 17;
        }
    }
}
