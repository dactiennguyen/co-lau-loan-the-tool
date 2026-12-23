using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/ui-colors.md#bố-cục-màn-đăng-nhập-đo-code
    public static class LoginScreenSpec
    {
        public const float ArtworkTop = 12;
        public static readonly Vector2 ArtworkPanelSize = new Vector2(455, 313.8f);
        public static readonly Vector2 ArtworkPanelOffset = new Vector2(0, 1);
        public static readonly Rect ArtworkTitle = new Rect(-164 * 1.2f + 455 / 2f, 179.5f - (250 - 106) * 1.2f, 328 * 1.2f, 20 * 1.2f);
        public static readonly Vector2 PanelSize = new Vector2(455, 345);
        public static readonly Vector2 PanelOffset = new Vector2(0, -5);
        public static readonly Rect Title = new Rect(92.5f, -12, 270, 33);

        static Rect Stage(float xFromCenter, float y, float w, float h) =>
            new Rect(xFromCenter * 1.2f + ArtworkPanelSize.x / 2, 179.5f - ArtworkTop - (250 - y) * 1.2f, w * 1.2f, h * 1.2f);

        public static readonly Rect Username = Stage(-164, 140, 328, 40);
        public static readonly Rect Password = Stage(-164, 188, 328, 40);
        public static readonly Rect Remember = Stage(-164, 232, 164, 24);
        public static readonly Rect Forgot = Stage(0, 236, 164, 16);
        public static readonly Rect LoginButton = Stage(-142, 272, 134, 40);
        public static readonly Rect RegisterButton = Stage(8, 272, 134, 40);
        public static readonly Rect AgreeBox = new Rect(33, 289, 25, 25);
        public static readonly Rect AgreeText = new Rect(62, 285, 370, 42);

        public const int TitleFont = 21, InputFont = 21, ButtonFont = 21, TextFont = 17;

        /// <summary>Chữ gợi ý của ô Mật khẩu khi máy đã ghi nhớ tài khoản: dấu che cho biết không phải gõ lại, không phải ký tự của mật
        /// khẩu (máy không giữ mật khẩu, chỉ giữ mã ghi nhớ). Ô vẫn trống; gõ vào là đăng nhập bằng mật khẩu như thường.</summary>
        public const string RememberedMask = "\u2022\u2022\u2022\u2022\u2022\u2022\u2022\u2022";

        public static readonly Rect Message = new Rect(31, 190, 393, 44);
        public const int ArtworkMessageFont = 15;

        public static readonly Rect ArtworkAgreement = new Rect(33, 241.8f, 393, 42);
        public static readonly Vector2 ClearSize = new Vector2(200, 28);
        public const string ArtResource = "GameLogin";

        /// <summary>
        /// Hàng mã xác nhận (thêm riêng, game gốc không có; chỉ hiện khi server đòi mã lúc đăng nhập,
        /// game-server/docs/rules/register-guard.md): ngay dưới ô Mật khẩu, cách như hai ô nhập cách nhau. Đỉnh khung giữ chỗ (không đẩy lên
        /// tên game, chữ 18+); mọi thứ dưới ô Mật khẩu và đáy khung lùi xuống <see cref="Shift"/>, ngang hay dọc đều còn chỗ dưới khung.
        /// Không có mã thì bố cục như cũ. Trong hàng xếp như màn Đăng ký (<see cref="RegisterSpec.CaptchaRow"/>); khung hẹp hơn nên nút đổi
        /// mã nhỏ hơn và ảnh nhiều ký tự bị thu lại cho ô nhập còn đủ chỗ.
        /// </summary>
        public static class Captcha
        {
            public static readonly float Shift = Password.y - Username.y;
            public static readonly Rect Row = new Rect(Password.x, Password.y + Shift, Password.width, Password.height);
            public const float PictureHeight = RegisterSpec.CaptchaPictureHeight, FramePad = RegisterSpec.CaptchaFramePad, Gap = RegisterSpec.CaptchaGap;
            public const float RefreshWidth = 96, MaxPictureWidth = 124;
            public const int RefreshFont = AuthArtSpec.Size14;
            /// <summary>Bản không ảnh (<c>AuthChrome</c>) khi có hàng mã: dòng báo lỗi nằm ở khoảng trống giữa hai nút và dòng đồng ý, đủ
            /// một dòng chữ không đè nút.</summary>
            public static readonly Rect PlainMessage = new Rect(Message.x, LoginButton.yMax + Shift, Message.width, AgreeText.y - LoginButton.yMax);
        }

        /// <summary>Màn đăng nhập khi dọc (stage units, y xuống; docs/remake/portrait-mode.md). Khung giữa màn như bản ngang:
        /// <c>sqht.create</c> 0xe336f0 đặt mọi thứ theo W/2, H/2 (khung 384 × 300 ở 0xe35d6c, ô theo y0 = H/2 − 110).</summary>
        public static class Portrait
        {
            // com.d.sqk.f() 0x243c9f4: sqo.g ? ui/bg_login_portrait (slot 0x340, 0x243d048) : ui/bg_login (0x348). sqht.c(sql) 0xe53d68
            // vẽ nó bằng sql.a(Texture, W, H) 0x2584f00: s = max(W/tw, H/th), đặt giữa (phủ kín, cắt hai bên).
            public const string Background = "ui/x1/bg_login_portrait.jpg";
            // sqht.u() 0xe4a35c (giả lập sqo.g, 500 × 1068): dải 18+ (0, 0); Phiên bản setPosition(W − 10, H − 10, topRight);
            // Thoát game (W − 10 − rộng, đáy Phiên bản − 8); Xóa dữ liệu (W − 10 − rộng, 10) từ đáy. Như nhau ở hai hướng.
            public const float Edge = 10, QuitGap = 8;
            // Xóa dữ liệu: sqhu.v() 1.2.0 (0xe943e0) cùng mã với sqht.u() 1.1.2 (so lệnh r2 04/12, chỉ khác số chuỗi), create cũng vậy
            // (Label lb-white-16, không setAlignment/pack): x = W − 10 − getWidth, đáy 10. Máy 1.2.0 (P-login.png) vẽ chữ ở 385…468, đáy
            // cách 12,4, tức getWidth ≈ 105,8 = rộng chữ 84,67 (chelthm 16) × 20/16, trong khi Phiên bản đúng W − 10. Bản ngang
            // (frida/b2-login.png) chữ cũng cách phải 32,4, đáy 12,5 = lề bản ngang UiSpec.Chrome (38, 15) / 1,2. Vì sao getWidth lớn hơn: còn mở.
            public static Vector2 ClearMargin => new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin) / HudStageSpec.Scale;
            // Phiên bản là Label lb-white-16 một dòng: chelthm 16, prefH 17,67 (gdx_layout.py font chelthm.fnt 16).
            public const float VersionHeight = 17.67f;
            public static float QuitTop => Edge + VersionHeight + QuitGap;
            // com.g.t.sqdo.a() 0x3824c14 (giả lập, sqo.g, chưa có HUD bản đồ sqlf.p): FPS ở (squ.a(10), H − squ.e() − 48 − 5 − cao chữ),
            // tức mép trên 53 dưới dải 18+ (−48 ở 0x3826564, −5 ở 0x3826580). Ngang: (10, 10) từ đáy.
            public const float FpsLeft = 10, FpsTop = 48 + 5;
            // sqht.x() 0xe52bd4 (giả lập): logo cao h = max(40, min(164, H/2 − 160)), rộng round(h · 1,6065574), tâm (W/2, H/2 + 150 + h/2)
            // trục y lên. Bản làm lại đặt logo riêng (LoginArt.logo, design/ui-art/login, giữ tỉ lệ) giữa đúng ô logo này; chưa có ảnh thì hiện tên game bằng chữ.
            public const float LogoMin = 40, LogoMax = 164, LogoTrim = 160, LogoAbovePanel = 150;
            public const float LogoAspect = 1.6065574f;
            public static float LogoHeight(float stageH) => Mathf.Max(LogoMin, Mathf.Min(LogoMax, stageH / 2 - LogoTrim));
            public static float LogoWidth(float stageH) => Mathf.Floor(LogoHeight(stageH) * LogoAspect + 0.5f);
            /// <summary>Tâm logo cao hơn tâm stage bao nhiêu (stage units).</summary>
            public static float LogoRaise(float stageH) => LogoAbovePanel + LogoHeight(stageH) / 2;
        }
    }
}
