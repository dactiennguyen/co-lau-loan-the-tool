using System;
using Games.Core.Auth;
using Games.Core.Net;
using Games.UI.Screens;

namespace Games
{
    /// <summary>
    /// Chế tạo cho menu và cửa sổ: Online là <see cref="Services.Craft"/> (server), Offline là nguồn giả của Games.Dev (đăng ký vào
    /// <see cref="Offline"/>, tính trên túi của HUD và cấp, giới tính của nhân vật). Bản build không có Games.Dev: Offline không có Chế tạo.
    /// </summary>
    public static class CraftSource
    {
        public static Func<HudState, Func<CharacterRecord>, ICraftService> Offline { get; set; }
    }
}
