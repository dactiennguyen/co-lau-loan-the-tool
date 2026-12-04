using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed class LoginArt : ScriptableObject
    {
        public Sprite background, panel, input, orange, green, red, checkOff, checkOn, age;
        public Sprite blue;
        /// <summary>Nền màn tải (ui/x1/splash.jpg).</summary>
        public Sprite splash;
        /// <summary>Nền màn Đăng nhập khi dọc (ui/x1/bg_login_portrait.jpg, <c>com.d.sqk.f()</c> khi <c>sqo.g</c>).</summary>
        public Sprite backgroundPortrait;
        public Font body, heading, field;

        public static LoginArt Load() => Resources.Load<LoginArt>(LoginScreenSpec.ArtResource);

        /// <summary>Nền theo hướng màn hình: dọc dùng ảnh dọc (nếu asset đã có), ngang dùng ảnh ngang.</summary>
        public Sprite Background => StageMode.Portrait && backgroundPortrait != null ? backgroundPortrait : background;
    }
}
