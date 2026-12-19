using System.Collections.Generic;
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

        /// <summary>Các hộp Khiêu chiến (test, mock).</summary>
        internal DuelInvite DuelDialogs => _windows.DuelInvite;

        /// <summary>Trận khiêu chiến bắt đầu: đóng các hộp Khiêu chiến còn mở.</summary>
        public void CloseDuelDialogs() => _windows.DuelInvite.CloseAll();

        /// <summary>Chế độ Online: cửa sổ "Trận đang diễn ra" và xem trận (game-server/docs/rules/arena.md#xem-trận). null: Offline, cửa sổ
        /// chỉ mở qua mock.</summary>
        public IArenaWatch ArenaWatch;

        /// <summary>Danh sách trận tới (WatchList): <paramref name="open"/> mở cửa sổ (dòng "Danh sách trận đấu" của Lôi Đài Quan), không thì
        /// chỉ vẽ lại cửa sổ đang mở (Làm mới).</summary>
        public void ArenaMatchesListed(bool open, IReadOnlyList<ArenaMatch> rows) => _windows.ArenaMatches.Listed(open, rows);

        /// <summary>Một trận mới hay vừa đổi số người xem (WatchMatch).</summary>
        public void ArenaMatchChanged(ArenaMatch m) => _windows.ArenaMatches.Changed(m);

        /// <summary>Một trận đã hết (WatchMatch).</summary>
        public void ArenaMatchRemoved(ulong id) => _windows.ArenaMatches.Removed(id);

        /// <summary>Đóng cửa sổ "Trận đang diễn ra" (bắt đầu xem, màn thế giới ẩn): báo server thôi gửi WatchMatch.</summary>
        public void CloseArenaMatches() => _windows.ArenaMatches.CloseList();

        /// <summary>Cửa sổ "Trận đang diễn ra" (test, mock).</summary>
        internal ArenaMatches ArenaMatchesWindow => _windows.ArenaMatches;
    }
}
