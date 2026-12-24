using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed class LoginArt : ScriptableObject
    {
        public Sprite background, panel, input, orange, green, red, checkOff, checkOn, age;
        public Sprite blue;
        /// <summary>Nền màn Đăng nhập khi dọc (ui/x1/bg_login_portrait.jpg, <c>com.d.sqk.f()</c> khi <c>sqo.g</c>). Màn tải dùng chung
        /// hai nền này như game gốc (chủ game chọn 24/12; 08/12–24/12 màn tải có ảnh riêng).</summary>
        public Sprite backgroundPortrait;
        /// <summary>Logo tên game (ui/x1/logo.png: hai dòng chữ; design/ui-art/login) cho màn dọc, và bản một dòng
        /// (ui/x1/logo_wide.png) cho dải trên khung đăng nhập khi ngang. Chưa nhập thì hiện tên game bằng chữ như cũ.</summary>
        public Sprite logo, logoWide;
        public Font body, heading, field;

        public static LoginArt Load() => Resources.Load<LoginArt>(LoginScreenSpec.ArtResource);

        /// <summary>Nền theo hướng màn hình: dọc dùng ảnh dọc (nếu asset đã có), ngang dùng ảnh ngang.</summary>
        public Sprite Background => StageMode.Portrait && backgroundPortrait != null ? backgroundPortrait : background;
    }
}
