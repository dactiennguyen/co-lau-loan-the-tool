using Games.Core.Arena;

namespace Games.UI.Screens
{
    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: lời mời khiêu chiến qua server (game-server/docs/rules/arena.md). null: Offline, hộp gửi vẫn mở nhưng
        /// Gửi báo chưa kết nối.</summary>
        public IDuelService DuelService;

        /// <summary>
        /// Mời người chơi <paramref name="name"/> khiêu chiến (lối vào cho menu chạm vào người chơi): mở hộp "Khiêu chiến" của game gốc
        /// (<see cref="Screens.DuelInvite.Open"/>). <paramref name="level"/>: cấp người đó, &lt; 0 khi không biết.
        /// </summary>
        public void DuelInvite(string name, int level = -1) => _windows.DuelInvite.Open(name, level);

        /// <summary>Có người mời mình (gói DuelInvited).</summary>
        public void DuelInvited(DuelInvitation invitation) => _windows.DuelInvite.Incoming(invitation);

        /// <summary>Người mình mời từ chối (gói DuelRefused).</summary>
        public void DuelRefused(string name) => _windows.DuelInvite.Refused(name);

        /// <summary>Trận khiêu chiến bắt đầu: đóng các hộp Khiêu chiến còn mở.</summary>
        public void CloseDuelDialogs() => _windows.DuelInvite.CloseAll();
    }
}
