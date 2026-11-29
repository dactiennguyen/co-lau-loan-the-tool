using UnityEngine;

namespace Games.UI
{
    /// <summary>
    /// Kích thước chuẩn của giao diện, theo đơn vị thiết kế: màn cao 600, rộng 1050 (ảnh nền 1050×600),
    /// màn rộng hơn thì thêm chiều ngang, giữ chiều cao (CanvasScaler khớp theo chiều cao).
    ///
    /// Đo trên ảnh chụp màn đăng nhập thật (2400×1080, 1 đơn vị = 1,8 px; vùng game 2306×1080 sau dải đen 94 px)
    /// và kích thước các hình trong APK (docs: captures/ui-assets-apk/sizes.tsv). Toạ độ trong khung là
    /// (x, y, rộng, cao) tính từ góc trên-trái của khung. Mục ghi "ước lượng" bị hộp thông báo che, cần đo lại.
    /// </summary>
    public static class UiSpec
    {
        public static readonly Vector2 Reference = new Vector2(1050, 600);
        public const float MatchHeight = 1f;

        public static class Login
        {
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

        public static class Register
        {
            /// <summary>Ước lượng: cùng khung với đăng nhập, cao thêm một ô nhập.</summary>
            public static readonly Vector2 PanelSize = new Vector2(455, 400);
            public static readonly Vector2 PanelOffset = new Vector2(0, -5);
            public static readonly Rect Title = new Rect(92.5f, -12, 270, 33);
            public static readonly Rect Username = new Rect(31, 36, 393, 45);
            public static readonly Rect Hint = new Rect(33, 82, 390, 20);
            public static readonly Rect Password = new Rect(31, 106, 393, 45);
            public static readonly Rect Confirm = new Rect(31, 162, 393, 45);
            public static readonly Rect Message = new Rect(31, 212, 393, 22);
            public static readonly Rect RegisterButton = new Rect(58, 297, 159, 41);
            public static readonly Rect BackButton = new Rect(238, 297, 159, 41);
            public static readonly Rect AgreeBox = new Rect(33, 344, 25, 25);
            public static readonly Rect AgreeText = new Rect(62, 340, 370, 42);
        }

        /// <summary>Các phần quanh màn đăng nhập (toạ độ theo mép màn).</summary>
        public static class Chrome
        {
            public static readonly Vector2 LogoSize = new Vector2(153, 97);
            public const float LogoTop = 15;
            /// <summary>Dòng phiên bản: cách mép phải 40, mép trên 17.</summary>
            public static readonly Vector2 VersionMargin = new Vector2(40, 17);
            public const int VersionFont = 19;
            /// <summary>Nút thoát: 170×36, cách mép phải 40, mép trên 47.</summary>
            public static readonly Vector2 QuitSize = new Vector2(170, 36);
            public static readonly Vector2 QuitMargin = new Vector2(40, 47);
            /// <summary>Huy hiệu độ tuổi: 295×57, cách mép trái 38, mép trên 15.</summary>
            public static readonly Vector2 AgeSize = new Vector2(295, 57);
            public static readonly Vector2 AgeMargin = new Vector2(38, 15);
            /// <summary>Chữ góc dưới (FPS, Xóa dữ liệu): cách mép 38–40, mép dưới 15.</summary>
            public const float BottomMargin = 15, SideMargin = 38;
            public const int BottomFont = 19;
        }

        /// <summary>Hộp thông báo giữa màn: 758×167, nút 117×40.</summary>
        public static class Notice
        {
            public static readonly Vector2 Size = new Vector2(758, 167);
            public static readonly Vector2 ButtonSize = new Vector2(117, 40);
            public const int TitleFont = 22, BodyFont = 19, ButtonFont = 19;
        }

        /// <summary>Kích thước gốc của các hình trong APK (đơn vị thiết kế = pixel của hình x1).</summary>
        public static class Native
        {
            public static readonly Vector2 Background = new Vector2(1050, 600);
            public static readonly Vector2 PanelLogin = new Vector2(384, 247);
            public static readonly Vector2 PanelLarge = new Vector2(768, 600);
            public static readonly Vector2 InputWide = new Vector2(432, 60);
            public static readonly Vector2 InputShort = new Vector2(242, 56);
            public static readonly Vector2 ButtonOrange = new Vector2(146, 48);
            public static readonly Vector2 ButtonBlue = new Vector2(185, 48);
            public static readonly Vector2 ButtonGreen = new Vector2(128, 48);
            public static readonly Vector2 Checkbox = new Vector2(24, 24);
            public static readonly Vector2 Tab = new Vector2(116, 50);
            public static readonly Vector2 Close = new Vector2(38, 38);
            public static readonly Vector2 Toast = new Vector2(420, 44);
            public static readonly Vector2 Logo = new Vector2(387, 189);
            public static readonly Vector2 Joystick = new Vector2(320, 320);
        }
    }
}
