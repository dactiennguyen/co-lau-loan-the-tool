using UnityEngine;

namespace Games.UI.Screens
{
    /// <summary>Liên kết đến hình và font của form đăng nhập trong kho GameAssets.</summary>
    public sealed class LoginArt : ScriptableObject
    {
        public Sprite background, panel, input, orange, green, red, checkOff, checkOn, age;
        /// <summary>btn-blue-2 (sqh.cy): nền TextButton "blue-bd-14" của skin, dùng cho nút "CHỌN" (com.g.sqe.a()). [Đo code]</summary>
        public Sprite blue;
        public Font body, heading, field;

        public static LoginArt Load() => Resources.Load<LoginArt>("GameLogin");
    }
}
