using System;
using Games.Core.Net;
using Games.UI.Screens;

namespace Games
{
    /// <summary>
    /// Pháp sư cho cửa sổ: Online là <see cref="Services.Smith"/> (server), Offline là nguồn giả của Games.Dev (đăng ký vào
    /// <see cref="Offline"/>, tính trên túi của HUD). Bản build không có Games.Dev: Offline không có Pháp sư.
    /// </summary>
    public static class SmithSource
    {
        public static Func<HudState, ISmithService> Offline { get; set; }
    }
}
