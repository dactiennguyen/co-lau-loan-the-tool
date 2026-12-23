using System;
using Games.Core.Arena;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public ArenaPanelState Arena { get; } = new ArenaPanelState();
    }

    /// <summary>
    /// Tab "Đấu" của bảng nhiệm vụ (docs/app/hud-windows.md#tab-đấu): chỉ có ở M29 (<c>sqeb.y</c> = map 28), vẽ theo ArenaStatus gần nhất
    /// và giờ máy lúc vẽ (đồng hồ "còn", "Tìm đối thủ..." tự đếm, server chỉ gửi lại khi đổi trạng thái).
    /// </summary>
    public sealed class ArenaPanelState
    {
        /// <summary>Đang đứng ở Đấu Trường (M29): bảng nhiệm vụ có ba tab.</summary>
        public bool InArena;
        /// <summary>ArenaStatus gần nhất; null là đang tải (<c>com.g.m.sqe.b</c> null).</summary>
        public ArenaStatus Status;
        /// <summary>Giờ máy (ms Unix) lúc vẽ; mock đặt giờ của ảnh chụp.</summary>
        public Func<long> Clock = () => GameClock.UtcNowMs;
    }
}
