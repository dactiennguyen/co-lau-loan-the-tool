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
            /// <summary>Tiêu đề: Label lb-while-bd-18 (x0, y0 − 34, 328, 20) (0xe38610…0xe38784); hộp cộng lại <see cref="ArtworkTop"/>. [Đo code]</summary>
            public static readonly Rect ArtworkTitle = new Rect(-164 * 1.2f + 455 / 2f, 179.5f - (250 - 106) * 1.2f, 328 * 1.2f, 20 * 1.2f);
            /// <summary>Khung đăng nhập 455×345, giữa màn, lệch xuống 5.</summary>
            public static readonly Vector2 PanelSize = new Vector2(455, 345);
            public static readonly Vector2 PanelOffset = new Vector2(0, -5);
            /// <summary>Thẻ tiêu đề "ĐĂNG NHẬP" nằm vắt trên mép trên của khung.</summary>
            public static readonly Rect Title = new Rect(92.5f, -12, 270, 33);
            /// <summary>
            /// Toạ độ của com.mh.sqht.create (0xe336f0), stage J2ME (trên xuống, cao 500), đổi sang khung ảnh: x tính từ giữa
            /// màn, y tính từ đỉnh stage. Gốc x0 = (W − 328) / 2 (0xe34e28), y0 = H / 2 − 150 + 40 = 140 (0xe34f58). Khung ảnh
            /// rộng 455 lệch lên 1 nên đỉnh ở 179,5 trên giữa màn; <see cref="ArtworkTop"/> được cộng sau. [Đo code]
            /// </summary>
            static Rect Stage(float xFromCenter, float y, float w, float h) =>
                new Rect(xFromCenter * 1.2f + ArtworkPanelSize.x / 2, 179.5f - ArtworkTop - (250 - y) * 1.2f, w * 1.2f, h * 1.2f);

            /// <summary>Ô tài khoản: setPosition(x0, H − y0 − 40), setSize(328, 40) (0xe3914c, 0xe3943c). [Đo code]</summary>
            public static readonly Rect Username = Stage(-164, 140, 328, 40);
            /// <summary>Ô mật khẩu: y0 + 48 (0xe3a6e0), 328 × 40 (0xe3ab20). [Đo code]</summary>
            public static readonly Rect Password = Stage(-164, 188, 328, 40);
            /// <summary>"Ghi nhớ đăng nhập": CheckBox (x0, y0 + 92, 164, 24, true) (0xe3bb88…0xe3bcf8). [Đo code]</summary>
            public static readonly Rect Remember = Stage(-164, 232, 164, 24);
            /// <summary>"Quên mật khẩu?": Label (W / 2, y0 + 96, 164, 16, căn 16 = Align.right) (0xe3c2cc…0xe3c6d4). [Đo code]</summary>
            public static readonly Rect Forgot = Stage(0, 236, 164, 16);
            /// <summary>"Máy chủ: …": TextField tf-14 khoá (x0, y0 + 120, 328, 40) (0xe3cff0…0xe3d158). [Đo code]</summary>
            public static readonly Rect Server = Stage(-164, 260, 328, 40);
            /// <summary>"CHỌN": TextButton blue-bd-14 (W / 2 + 100, y0 + 124, 60, 32) (0xe3d7a4…0xe3dbbc). [Đo code]</summary>
            public static readonly Rect ServerPick = Stage(100, 264, 60, 32);
            /// <summary>"ĐĂNG NHẬP": TextButton orange (W / 2 − 142, y0 + 168, 134, 40) (0xe3ea54…0xe3ee44). [Đo code]</summary>
            public static readonly Rect LoginButton = Stage(-142, 308, 134, 40);
            /// <summary>"ĐĂNG KÝ": TextButton green (W / 2 + 8, y0 + 168, 134, 40) (0xe3f014…0xe3f434). [Đo code]</summary>
            public static readonly Rect RegisterButton = Stage(8, 308, 134, 40);
            public static readonly Rect AgreeBox = new Rect(33, 289, 25, 25);
            public static readonly Rect AgreeText = new Rect(62, 285, 370, 42);

            public const int TitleFont = 21, InputFont = 21, ButtonFont = 21, TextFont = 17;
        }
    }
}
